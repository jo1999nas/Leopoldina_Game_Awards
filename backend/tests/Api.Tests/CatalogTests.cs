using System.Net;
using System.Net.Http.Json;
using Api.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

[Collection("Api")]
public class CatalogTests(ApiFactory factory){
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
    public async Task AdminEndpoints_RequireAdminRole()
    {
        var anon = CreateClient();
        await AttachCsrfAsync(anon);
        var anonRes = await anon.PostAsJsonAsync("/api/genres", new CreateGenreRequest("Aventura"));
        Assert.Equal(HttpStatusCode.Unauthorized, anonRes.StatusCode);

        var voter = CreateClient();
        await AttachCsrfAsync(voter);
        var reg = await voter.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("catalog_voter", "catalog_voter@test.local", "VoterPass123"));
        reg.EnsureSuccessStatusCode();

        await AttachCsrfAsync(voter);
        var voterRes = await voter.PostAsJsonAsync("/api/genres", new CreateGenreRequest("Aventura"));
        Assert.Equal(HttpStatusCode.Forbidden, voterRes.StatusCode);
    }

    [Fact]
    public async Task Admin_CanManage_Genres_Games_And_Categories()
    {
        var admin = CreateClient();
        await AttachCsrfAsync(admin);
        var loginRes = await admin.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("admin@test.local", "AdminPass123"));
        loginRes.EnsureSuccessStatusCode();

        // Criar gênero
        await AttachCsrfAsync(admin);
        var genreRes = await admin.PostAsJsonAsync("/api/genres", new CreateGenreRequest("RPG"));
        Assert.Equal(HttpStatusCode.Created, genreRes.StatusCode);
        var genre = (await genreRes.Content.ReadFromJsonAsync<GenreResponse>())!;

        // Gênero duplicado -> 409 Conflict
        var dupGenreRes = await admin.PostAsJsonAsync("/api/genres", new CreateGenreRequest("rpg"));
        Assert.Equal(HttpStatusCode.Conflict, dupGenreRes.StatusCode);

        // Criar jogo
        var gameRes = await admin.PostAsJsonAsync("/api/games",
            new UpsertGameRequest("Chrono Test", 2026, genre.Id));
        Assert.Equal(HttpStatusCode.Created, gameRes.StatusCode);
        var game = (await gameRes.Content.ReadFromJsonAsync<GameResponse>())!;
        Assert.True(game.IsActive);

        // Desativar jogo
        var patchRes = await admin.PatchAsJsonAsync($"/api/games/{game.Id}/status", new UpdateStatusRequest(false));
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);

        var activeGames = await admin.GetFromJsonAsync<List<GameResponse>>("/api/games?activeOnly=true");
        Assert.DoesNotContain(activeGames!, g => g.Id == game.Id);

        // Criar categoria geral (sem gênero) e categoria por gênero
        var gotyRes = await admin.PostAsJsonAsync("/api/categories",
            new UpsertCategoryRequest("Jogo do Ano", "Melhor jogo lançado no ano.", null));
        Assert.Equal(HttpStatusCode.Created, gotyRes.StatusCode);

        var rpgCatRes = await admin.PostAsJsonAsync("/api/categories",
            new UpsertCategoryRequest("Melhor RPG", "Melhor RPG do ano.", genre.Id));
        Assert.Equal(HttpStatusCode.Created, rpgCatRes.StatusCode);
    }
}