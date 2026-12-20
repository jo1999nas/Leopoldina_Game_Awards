using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

public record RegisterRequest(
    [Required, MinLength(3), MaxLength(50)] string UserName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password);

public record LoginRequest(
    [Required] string Email,
    [Required] string Password);

public record UserResponse(
    Guid Id,
    string UserName,
    string Email,
    IReadOnlyList<string> Roles);