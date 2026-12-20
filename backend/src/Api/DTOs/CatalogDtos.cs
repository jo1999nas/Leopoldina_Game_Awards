using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

public record GenreResponse(Guid Id, string Name);
public record CreateGenreRequest([Required, MinLength(2), MaxLength(80)] string Name);

public record GameResponse(Guid Id, string Name, int ReleaseYear, Guid GenreId, string GenreName, bool IsActive);
public record UpsertGameRequest(
    [Required, MinLength(1), MaxLength(200)] string Name,
    [Range(1970, 2100)] int ReleaseYear,
    [Required] Guid GenreId);

public record CategoryResponse(Guid Id, string Name, string Description, Guid? GenreId, string? GenreName, bool IsActive);
public record UpsertCategoryRequest(
    [Required, MinLength(2), MaxLength(120)] string Name,
    [Required, MinLength(4), MaxLength(500)] string Description,
    Guid? GenreId);

public record UpdateStatusRequest(bool IsActive);