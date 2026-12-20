using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

public record CreateEditionRequest(
    [Range(2000, 2100)] int Year,
    [Required, MinLength(3), MaxLength(120)] string Name);

public record AddCategoryToEditionRequest([Required] Guid CategoryId);

public record CategoryAwardResponse(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    Guid? GenreId,
    string? GenreName);

public record EditionResponse(
    Guid Id,
    int Year,
    string Name,
    DateTimeOffset CreatedAt,
    IReadOnlyList<CategoryAwardResponse> Categories);

public record CreateElectionRequest(
    [Required] Guid CategoryAwardId,
    [Required] DateTimeOffset OpensAt,
    [Required] DateTimeOffset ClosesAt);

public record ScheduleElectionRequest(
    [Required] DateTimeOffset OpensAt,
    [Required] DateTimeOffset ClosesAt);

public record ElectionResponse(
    Guid Id,
    Guid CategoryAwardId,
    Guid EditionId,
    int EditionYear,
    string EditionName,
    Guid CategoryId,
    string CategoryName,
    string Type,
    string Status,
    string EffectiveStatus,
    DateTimeOffset? OpensAt,
    DateTimeOffset? ClosesAt,
    DateTimeOffset? TalliedAt,
    DateTimeOffset? ResultsPublishedAt,
    int OptionCount);

public record RoundOptionResponse(
    Guid Id,
    Guid GameId,
    string GameName,
    int ReleaseYear,
    string GenreName);