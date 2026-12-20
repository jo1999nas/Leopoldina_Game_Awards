using System.Net;
using System.Net.Http.Json;
using Api.Data;
using Api.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

public class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
        private HttpClient CreateClientWithCookies() =>
            factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
    private static async Task AttachCsrfAsync(HttpClient client)
    {
        var csrfRes = await client.GetAsync("/api/auth/csrf");
        csrfRes.EnsureSuccessStatusCode();

        var setCookies = csrfRes.Headers.GetValues("Set-Cookie");
        var xsrfCookie = setCookies.First(c => c.StartsWith("XSRF-TOKEN="));
        var token = xsrfCookie.Split(';')[0]["XSRF-TOKEN=".Length..];
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", Uri.UnescapeDataString(token));
    }

    [Fact]
    public async Task Me_WithoutAuth_Returns401()
    {
        var client = CreateClientWithCookies();
        var res = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Register_Login_Me_Logout_FlowWorks()
    {
        var client = CreateClientWithCookies();
        await AttachCsrfAsync(client);

        // Register
        var regRes = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("voter1", "voter1@test.local", "VoterPass123"));
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);

        var createdUser = await regRes.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(createdUser);
        Assert.Contains(AppRoles.Voter, createdUser.Roles);

        // Me (autenticado pelo cookie do registro)
        var meRes = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);

        // Logout (precisa de CSRF)
        await AttachCsrfAsync(client);
        var logoutRes = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logoutRes.StatusCode);

        // Me após logout -> 401
        var meAfterLogout = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meAfterLogout.StatusCode);

        // Login com admin semeado
        await AttachCsrfAsync(client);
        var loginRes = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("admin@test.local", "AdminPass123"));
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        var adminUser = await loginRes.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(adminUser);
        Assert.Contains(AppRoles.Admin, adminUser.Roles);
    }
}