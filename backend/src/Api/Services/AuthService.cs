using Api.Data;
using Api.DTOs;
using Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Api.Services;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    TimeProvider timeProvider)
{
    public async Task<(bool Succeeded, UserResponse? User, IEnumerable<string> Errors)> RegisterAsync(RegisterRequest request)
    {
        var user = new ApplicationUser
        {
            UserName = request.UserName.Trim(),
            Email = request.Email.Trim(),
            CreatedAt = timeProvider.GetUtcNow()
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return (false, null, createResult.Errors.Select(e => e.Description));

        await userManager.AddToRoleAsync(user, AppRoles.Voter);
        await signInManager.SignInAsync(user, isPersistent: false);

        var roles = await userManager.GetRolesAsync(user);
        return (true, ToResponse(user, roles), []);
    }

    public async Task<UserResponse?> LoginAsync(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            return null;

        var result = await signInManager.PasswordSignInAsync(
            user, request.Password, isPersistent: false, lockoutOnFailure: true);

        if (!result.Succeeded)
            return null;

        var roles = await userManager.GetRolesAsync(user);
        return ToResponse(user, roles);
    }

    public Task LogoutAsync() => signInManager.SignOutAsync();

    public async Task<UserResponse?> GetCurrentUserAsync(System.Security.Claims.ClaimsPrincipal principal)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
            return null;

        var roles = await userManager.GetRolesAsync(user);
        return ToResponse(user, roles);
    }

    private static UserResponse ToResponse(ApplicationUser user, IList<string> roles) =>
        new(user.Id, user.UserName ?? "", user.Email ?? "", roles.ToList());
}