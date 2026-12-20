using System.Net;
using System.Net.Http.Json;
using Api.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

[Collection("Api")]
public class TallyAndResultsTests(ApiFactory factory)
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
    public async Task FullCycle_NominationTie_FinalCoWinners_And_VoidedElection()
    {
        var t0 = new DateTimeOffset(2028, 12, 1, 12, 0, 0, TimeSpan.Zero);
        factory.Clock.SetUtcNow(t0);

        try
        {
            var admin = CreateClient();
            await AttachCsrfAsync(admin);
            (await admin.PostAsJsonAsync("/api/auth/login",
                new LoginRequest("admin@test.local", "AdminPass123"))).EnsureSuccessStatusCode();
            await AttachCsrfAsync(admin);

            var genre = (await (await admin.PostAsJsonAsync("/api/genres",
                new CreateGenreRequest("Strategy"))).Content.ReadFromJsonAsync<GenreResponse>())!;

            // 7 jogos em 2028
            var games = new List<GameResponse>();
            for (var i = 1; i <= 7; i++)
            {
                var g = (await (await admin.PostAsJsonAsync("/api/games",
                    new UpsertGameRequest($"Strat {i}", 2028, genre.Id))).Content.ReadFromJsonAsync<GameResponse>())!;
                games.Add(g);
            }

            var catMain = (await (await admin.PostAsJsonAsync("/api/categories",
                new UpsertCategoryRequest("Melhor Estratégia", "Melhor jogo de estratégia.", genre.Id))).Content.ReadFromJsonAsync<CategoryResponse>())!;

            var catEmpty = (await (await admin.PostAsJsonAsync("/api/categories",
                new UpsertCategoryRequest("Estratégia Vazia", "Para testar impugnação.", genre.Id))).Content.ReadFromJsonAsync<CategoryResponse>())!;

            var edition = (await (await admin.PostAsJsonAsync("/api/editions",
                new CreateEditionRequest(2028, "Leopoldina Game Awards 2028"))).Content.ReadFromJsonAsync<EditionResponse>())!;

            var caMain = (await (await admin.PostAsJsonAsync($"/api/editions/{edition.Id}/categories",
                new AddCategoryToEditionRequest(catMain.Id))).Content.ReadFromJsonAsync<CategoryAwardResponse>())!;
            var caEmpty = (await (await admin.PostAsJsonAsync($"/api/editions/{edition.Id}/categories",
                new AddCategoryToEditionRequest(catEmpty.Id))).Content.ReadFromJsonAsync<CategoryAwardResponse>())!;

            var nomMain = (await (await admin.PostAsJsonAsync("/api/elections",
                new CreateElectionRequest(caMain.Id, t0.AddHours(1), t0.AddHours(2)))).Content.ReadFromJsonAsync<ElectionResponse>())!;
            var nomEmpty = (await (await admin.PostAsJsonAsync("/api/elections",
                new CreateElectionRequest(caEmpty.Id, t0.AddHours(1), t0.AddHours(2)))).Content.ReadFromJsonAsync<ElectionResponse>())!;

            var options = (await admin.GetFromJsonAsync<List<RoundOptionResponse>>($"/api/elections/{nomMain.Id}/options"))!;
            // Ordenar para ter índices previsíveis: o0..o6
            var opts = options.OrderBy(o => o.GameName).ToList();

            // Criar 2 votantes
            var voter1 = CreateClient();
            await AttachCsrfAsync(voter1);
            (await voter1.PostAsJsonAsync("/api/auth/register",
                new RegisterRequest("tally_v1", "tally_v1@test.local", "VoterPass123"))).EnsureSuccessStatusCode();
            await AttachCsrfAsync(voter1);

            var voter2 = CreateClient();
            await AttachCsrfAsync(voter2);
            (await voter2.PostAsJsonAsync("/api/auth/register",
                new RegisterRequest("tally_v2", "tally_v2@test.local", "VoterPass123"))).EnsureSuccessStatusCode();
            await AttachCsrfAsync(voter2);

            // Abrir indicação
            factory.Clock.SetUtcNow(t0.AddHours(1).AddMinutes(5));

            // V1: [o0(5), o1(4), o2(3), o3(2), o4(1)]
            // V2: [o0(5), o1(4), o2(3), o3(2), o5(1)]
            // Resultado: o0=10, o1=8, o2=6, o3=4, o4=1, o5=1 (empate em 5º!), o6=0 (fora)
            (await voter1.PostAsJsonAsync($"/api/elections/{nomMain.Id}/vote",
                new VoteRequest([opts[0].Id, opts[1].Id, opts[2].Id, opts[3].Id, opts[4].Id]))).EnsureSuccessStatusCode();
            (await voter2.PostAsJsonAsync($"/api/elections/{nomMain.Id}/vote",
                new VoteRequest([opts[0].Id, opts[1].Id, opts[2].Id, opts[3].Id, opts[5].Id]))).EnsureSuccessStatusCode();

            // Encerrar indicação
            factory.Clock.SetUtcNow(t0.AddHours(2).AddMinutes(5));

            // Apurar eleição vazia -> Voided
            var voidRes = await admin.PostAsync($"/api/elections/{nomEmpty.Id}/tally", null);
            Assert.Equal(HttpStatusCode.OK, voidRes.StatusCode);
            var voidTally = (await voidRes.Content.ReadFromJsonAsync<TallyResponse>())!;
            Assert.Equal("Voided", voidTally.Status);

            // Apurar indicação principal -> 6 finalistas (empate em 5º) + cria Final
            var tallyRes = await admin.PostAsync($"/api/elections/{nomMain.Id}/tally", null);
            Assert.Equal(HttpStatusCode.OK, tallyRes.StatusCode);
            var tally = (await tallyRes.Content.ReadFromJsonAsync<TallyResponse>())!;
            Assert.Equal("Tallied", tally.Status);
            Assert.NotNull(tally.FinalElectionId);
            Assert.Equal(6, tally.Entries.Count);

            // Resultados não publicados devem ficar ocultos -> 404
            var hiddenRes = await voter1.GetAsync($"/api/elections/{nomMain.Id}/results");
            Assert.Equal(HttpStatusCode.NotFound, hiddenRes.StatusCode);

            // Publicar indicação -> público vê apenas finalistas (sem pontos)
            (await admin.PostAsync($"/api/elections/{nomMain.Id}/publish-results", null)).EnsureSuccessStatusCode();
            var pubNom = (await voter1.GetFromJsonAsync<ElectionResultsResponse>($"/api/elections/{nomMain.Id}/results"))!;
            Assert.Equal(6, pubNom.Entries.Count);
            Assert.All(pubNom.Entries, e => Assert.Null(e.Points));

            // Agendar a Final
            var finalId = tally.FinalElectionId!.Value;
            var now = t0.AddHours(2).AddMinutes(10);
            factory.Clock.SetUtcNow(now);
            (await admin.PutAsJsonAsync($"/api/elections/{finalId}/schedule",
                new ScheduleElectionRequest(now.AddMinutes(10), now.AddHours(1)))).EnsureSuccessStatusCode();

            var finalOpts = (await admin.GetFromJsonAsync<List<RoundOptionResponse>>($"/api/elections/{finalId}/options"))!;
            Assert.Equal(6, finalOpts.Count);

            // Abrir Final e votar em 2 jogos diferentes -> empate em 1º (co-vencedores)
            factory.Clock.SetUtcNow(now.AddMinutes(20));
            (await voter1.PostAsJsonAsync($"/api/elections/{finalId}/vote",
                new VoteRequest([finalOpts[0].Id]))).EnsureSuccessStatusCode();
            (await voter2.PostAsJsonAsync($"/api/elections/{finalId}/vote",
                new VoteRequest([finalOpts[1].Id]))).EnsureSuccessStatusCode();

            // Encerrar, apurar e publicar Final
            factory.Clock.SetUtcNow(now.AddHours(2));
            (await admin.PostAsync($"/api/elections/{finalId}/tally", null)).EnsureSuccessStatusCode();
            (await admin.PostAsync($"/api/elections/{finalId}/publish-results", null)).EnsureSuccessStatusCode();

            var finalResults = (await voter1.GetFromJsonAsync<ElectionResultsResponse>($"/api/elections/{finalId}/results"))!;
            Assert.Equal(2, finalResults.Entries.Count(e => e.IsWinner));

            var winners = (await voter1.GetFromJsonAsync<List<CategoryWinnerResponse>>($"/api/categories/{catMain.Id}/winners"))!;
            Assert.Single(winners);
            Assert.Equal(2, winners[0].Winners.Count);
        }
        finally
        {
            factory.Clock.Reset();
        }
    }
}