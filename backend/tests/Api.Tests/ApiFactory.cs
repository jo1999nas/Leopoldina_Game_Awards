using Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static string GetTestConnectionString()
    {
        var password = Environment.GetEnvironmentVariable("TEST_DB_PASSWORD") ?? "change_me";
        return $"Host=db;Database=lga_test;Username=lga;Password={password}";
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", GetTestConnectionString());
        builder.UseSetting("SeedAdmin:Email", "admin@test.local");
        builder.UseSetting("SeedAdmin:UserName", "admin_test");
        builder.UseSetting("SeedAdmin:Password", "AdminPass123");
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        await DbSeeder.SeedAuthAsync(Services, Services.GetRequiredService<IConfiguration>(), TimeProvider.System);
    }

    public new Task DisposeAsync() => base.DisposeAsync().AsTask();
}

[CollectionDefinition("Api")]
public class ApiCollection : ICollectionFixture<ApiFactory>;