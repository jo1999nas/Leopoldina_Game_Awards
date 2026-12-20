using System.Net;
using System.Net.Http.Json;
using Api.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

[Collection("Api")]
public class ElectionTests(ApiFactory factory)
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
    public async Task Edition_Snapshot_And_EffectiveStatus_Lifecycle()
    {
        var t0 = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        factory.Clock.SetUtcNow(t0);

        try
        {
            var admin = CreateClient();
            await AttachCsrfAsync(admin);
            var loginRes = await admin.PostAsJsonAsync("/api/auth/login",
                new LoginRequest("admin@test.local", "AdminPass123"));
            loginRes.EnsureSuccessStatusCode();
            await AttachCsrfAsync(admin);

            // Criar gênero, jogo elegível (2026) e jogo não elegível (2025)
            var genre = (await (await admin.PostAsJsonAsync("/api/genres",
                new CreateGenreRequest("Indie"))).Content.ReadFromJsonAsync<GenreResponse>())!;

            var game2026 = (await (await admin.PostAsJsonAsync("/api/games",
                new UpsertGameRequest("Indie Gem 2026", 2026, genre.Id))).Content.ReadFromJsonAsync<GameResponse>())!;

            await admin.PostAsJsonAsync("/api/games",
                new UpsertGameRequest("Old Indie 2025", 2025, genre.Id));

            var cat = (await (await admin.PostAsJsonAsync("/api/categories",
                new UpsertCategoryRequest("Melhor Indie", "Melhor jogo indie do ano.", genre.Id))).Content.ReadFromJsonAsync<CategoryResponse>())!;

            // Criar edição 2026 e associar categoria
            var edition = (await (await admin.PostAsJsonAsync("/api/editions",
                new CreateEditionRequest(2026, "Leopoldina Game Awards 2026"))).Content.ReadFromJsonAsync<EditionResponse>())!;

            var caRes = await admin.PostAsJsonAsync($"/api/editions/{edition.Id}/categories",
                new AddCategoryToEditionRequest(cat.Id));
            Assert.Equal(HttpStatusCode.Created, caRes.StatusCode);
            var ca = (await caRes.Content.ReadFromJsonAsync<CategoryAwardResponse>())!;

            // Agendar eleição para abrir em t0 + 1h e fechar em t0 + 2h
            var elRes = await admin.PostAsJsonAsync("/api/elections",
                new CreateElectionRequest(ca.Id, t0.AddHours(1), t0.AddHours(2)));
            Assert.Equal(HttpStatusCode.Created, elRes.StatusCode);
            var election = (await elRes.Content.ReadFromJsonAsync<ElectionResponse>())!;
            Assert.Equal("Scheduled", election.EffectiveStatus);
            Assert.Equal(1, election.OptionCount);

            var options = await admin.GetFromJsonAsync<List<RoundOptionResponse>>($"/api/elections/{election.Id}/options");
            Assert.Single(options!);
            Assert.Equal(game2026.Id, options![0].GameId);

            // Avançar relógio para dentro da janela -> EffectiveStatus = Open
            factory.Clock.SetUtcNow(t0.AddHours(1).AddMinutes(10));
            var openEl = (await admin.GetFromJsonAsync<ElectionResponse>($"/api/elections/{election.Id}"))!;
            Assert.Equal("Open", openEl.EffectiveStatus);

            // Após abrir, não pode mais alterar datas (409 Conflict)
            var reschedRes = await admin.PutAsJsonAsync($"/api/elections/{election.Id}/schedule",
                new ScheduleElectionRequest(t0.AddHours(3), t0.AddHours(4)));
            Assert.Equal(HttpStatusCode.Conflict, reschedRes.StatusCode);

            // Avançar relógio para após o fechamento -> EffectiveStatus = Closed
            factory.Clock.SetUtcNow(t0.AddHours(3));
            var closedEl = (await admin.GetFromJsonAsync<ElectionResponse>($"/api/elections/{election.Id}"))!;
            Assert.Equal("Closed", closedEl.EffectiveStatus);
        }
        finally
        {
            factory.Clock.Reset();
        }
    }
}