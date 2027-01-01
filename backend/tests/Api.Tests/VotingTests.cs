using System.Net;
using System.Net.Http.Json;
using Api.Data;
using Api.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Api.Tests;

[Collection("Api")]
public class VotingTests(ApiFactory factory)
{
    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    private static async Task AttachCsrfAsync(HttpClient client)
    {
        var csrfRes = await client.GetAsync("/api/auth/csrf");
        csrfRes.EnsureSuccessStatusCode();
        var xsrfCookie = csrfRes.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("XSRF-TOKEN="));
        var token = xsrfCookie.Split(';')[0]["XSRF-TOKEN=".Length..];
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", Uri.UnescapeDataString(token));
    }

    [Fact]
    public async Task NominationVoting_Enforces_Window_RankCount_Uniqueness_And_Immutability()
    {
        var t0 = new DateTimeOffset(2027, 12, 1, 12, 0, 0, TimeSpan.Zero);
        factory.Clock.SetUtcNow(t0);

        try
        {
            var admin = CreateClient();
            await AttachCsrfAsync(admin);
            (await admin.PostAsJsonAsync("/api/auth/login",
                new LoginRequest("admin@test.local", "AdminPass123"))).EnsureSuccessStatusCode();
            await AttachCsrfAsync(admin);

            var genre = (await (await admin.PostAsJsonAsync("/api/genres",
                new CreateGenreRequest("Action"))).Content.ReadFromJsonAsync<GenreResponse>())!;

            // 6 jogos elegíveis em 2027 -> indicação exige min(5, 6) = 5 escolhas
            for (var i = 1; i <= 6; i++)
            {
                (await admin.PostAsJsonAsync("/api/games",
                    new UpsertGameRequest($"Action Game {i}", 2027, genre.Id))).EnsureSuccessStatusCode();
            }

            var cat = (await (await admin.PostAsJsonAsync("/api/categories",
                new UpsertCategoryRequest("Melhor Ação", "Melhor jogo de ação.", genre.Id))).Content.ReadFromJsonAsync<CategoryResponse>())!;

            var edition = (await (await admin.PostAsJsonAsync("/api/editions",
                new CreateEditionRequest(2027, "Leopoldina Game Awards 2027"))).Content.ReadFromJsonAsync<EditionResponse>())!;

            var ca = (await (await admin.PostAsJsonAsync($"/api/editions/{edition.Id}/categories",
                new AddCategoryToEditionRequest(cat.Id))).Content.ReadFromJsonAsync<CategoryAwardResponse>())!;

            var election = (await (await admin.PostAsJsonAsync("/api/elections",
                new CreateElectionRequest(ca.Id, t0.AddHours(1), t0.AddHours(2)))).Content.ReadFromJsonAsync<ElectionResponse>())!;

            var options = (await admin.GetFromJsonAsync<List<RoundOptionResponse>>($"/api/elections/{election.Id}/options"))!;
            Assert.Equal(6, options.Count);

            // Registrar votante
            var voter = CreateClient();
            await AttachCsrfAsync(voter);
            (await voter.PostAsJsonAsync("/api/auth/register",
                new RegisterRequest("voter_vote", "voter_vote@test.local", "VoterPass123"))).EnsureSuccessStatusCode();
            await AttachCsrfAsync(voter);

            var top5 = options.Take(5).Select(o => o.Id).ToList();

            // 1. Antes da abertura -> 409 Conflict
            var earlyVote = await voter.PostAsJsonAsync($"/api/elections/{election.Id}/vote", new VoteRequest(top5));
            Assert.Equal(HttpStatusCode.Conflict, earlyVote.StatusCode);

            // Abrir janela
            factory.Clock.SetUtcNow(t0.AddHours(1).AddMinutes(5));

            // Admin não pode votar nem consultar participações pessoais -> 403 Forbidden
            var adminVoteRes = await admin.PostAsJsonAsync($"/api/elections/{election.Id}/vote", new VoteRequest(top5));
            Assert.Equal(HttpStatusCode.Forbidden, adminVoteRes.StatusCode);

            var adminHistoryRes = await admin.GetAsync("/api/elections/my-participations");
            Assert.Equal(HttpStatusCode.Forbidden, adminHistoryRes.StatusCode);

            // 2. Quantidade errada (3 em vez de 5) -> 400 Bad Request
            var wrongCount = await voter.PostAsJsonAsync($"/api/elections/{election.Id}/vote",
                new VoteRequest(top5.Take(3).ToList()));
            Assert.Equal(HttpStatusCode.BadRequest, wrongCount.StatusCode);

            // 3. Jogo repetido -> 400 Bad Request
            var dupOption = await voter.PostAsJsonAsync($"/api/elections/{election.Id}/vote",
                new VoteRequest([top5[0], top5[0], top5[1], top5[2], top5[3]]));
            Assert.Equal(HttpStatusCode.BadRequest, dupOption.StatusCode);

            // 4. Opção inexistente -> 400 Bad Request
            var badOption = await voter.PostAsJsonAsync($"/api/elections/{election.Id}/vote",
                new VoteRequest([top5[0], top5[1], top5[2], top5[3], Guid.NewGuid()]));
            Assert.Equal(HttpStatusCode.BadRequest, badOption.StatusCode);

            // 5. Voto válido -> 201 Created
            var okVote = await voter.PostAsJsonAsync($"/api/elections/{election.Id}/vote", new VoteRequest(top5));
            Assert.Equal(HttpStatusCode.Created, okVote.StatusCode);

            var part = (await voter.GetFromJsonAsync<ParticipationResponse>($"/api/elections/{election.Id}/participation"))!;
            Assert.True(part.HasVoted);
            Assert.NotNull(part.SubmittedAt);

            // Histórico de participações do votante
            var history = (await voter.GetFromJsonAsync<List<ParticipationHistoryItem>>("/api/elections/my-participations"))!;
            Assert.Contains(history, h => h.VotingRoundId == election.Id);

            // Estatísticas agregadas: Voter recebe 403, Admin vê TotalParticipants = 1
            var voterStatsRes = await voter.GetAsync($"/api/elections/{election.Id}/stats");
            Assert.Equal(HttpStatusCode.Forbidden, voterStatsRes.StatusCode);

            var adminStats = (await admin.GetFromJsonAsync<ElectionStatsResponse>($"/api/elections/{election.Id}/stats"))!;
            Assert.Equal(1, adminStats.TotalParticipants);

            // 6. Voto duplicado -> 409 Conflict
            var secondVote = await voter.PostAsJsonAsync($"/api/elections/{election.Id}/vote", new VoteRequest(top5));
            Assert.Equal(HttpStatusCode.Conflict, secondVote.StatusCode);

            // 7. Trigger de imutabilidade no banco impede UPDATE/DELETE mesmo em SQL direto
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var ballotCount = await db.Ballots.CountAsync(b => b.VotingRoundId == election.Id);
            Assert.Equal(1, ballotCount);

            var ex = await Assert.ThrowsAsync<PostgresException>(() =>
                db.Database.ExecuteSqlRawAsync("DELETE FROM \"Ballots\""));
            Assert.Contains("imutáveis", ex.Message);
        }
        finally
        {
            factory.Clock.Reset();
        }
    }
}