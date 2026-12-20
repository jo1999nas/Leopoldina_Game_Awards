using Api.DTOs;
using Api.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService authService, IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("csrf")]
    [IgnoreAntiforgeryToken]
    public IActionResult GetCsrfToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false, // React precisa ler para enviar no header X-XSRF-TOKEN
            SameSite = SameSiteMode.Strict,
            Secure = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsProduction()
        });
        return NoContent();
    }

    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        var (succeeded, user, errors) = await authService.RegisterAsync(request);
        if (!succeeded)
        {
            foreach (var error in errors)
                ModelState.AddModelError(string.Empty, error);
            return ValidationProblem(ModelState);
        }

        return CreatedAtAction(nameof(Me), user);
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserResponse>> Login(LoginRequest request)
    {
        var user = await authService.LoginAsync(request);
        if (user is null)
            return Problem(title: "Credenciais inválidas.", statusCode: StatusCodes.Status401Unauthorized);

        return Ok(user);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await authService.LogoutAsync();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me()
    {
        var user = await authService.GetCurrentUserAsync(User);
        if (user is null)
            return Unauthorized();

        return Ok(user);
    }
}