namespace Api.DTOs;

public record ResultEntryResponse(
    Guid GameId,
    string GameName,
    int ReleaseYear,
    string GenreName,
    int? Points,
    int? VoteCount,
    int? Position,
    bool IsWinner);

public record TallyResponse(
    Guid VotingRoundId,
    string Type,
    string Status,
    DateTimeOffset TalliedAt,
    Guid? FinalElectionId,
    IReadOnlyList<ResultEntryResponse> Entries);

public record ElectionResultsResponse(
    Guid VotingRoundId,
    int EditionYear,
    string EditionName,
    Guid CategoryId,
    string CategoryName,
    string Type,
    DateTimeOffset PublishedAt,
    IReadOnlyList<ResultEntryResponse> Entries);

public record CategoryWinnerResponse(
    int EditionYear,
    string EditionName,
    Guid VotingRoundId,
    IReadOnlyList<ResultEntryResponse> Winners);