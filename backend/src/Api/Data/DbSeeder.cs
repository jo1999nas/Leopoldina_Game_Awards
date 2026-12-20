using Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Api.Data;

public static class AppRoles
{
    public const string Voter = "Voter";
    public const string Admin = "Admin";
}

public static class DbSeeder
{
    public static async Task SeedAuthAsync(IServiceProvider services, IConfiguration config, TimeProvider timeProvider)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var roleName in new[] { AppRoles.Voter, AppRoles.Admin })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        }

        var email = config["SeedAdmin:Email"];
        var userName = config["SeedAdmin:UserName"];
        var password = config["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            return;

        if (await userManager.FindByEmailAsync(email) is not null)
            return;

        var admin = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            EmailConfirmed = true,
            CreatedAt = timeProvider.GetUtcNow()
        };

        var result = await userManager.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Falha ao criar admin inicial: {errors}");
        }

        await userManager.AddToRoleAsync(admin, AppRoles.Admin);
    }
}