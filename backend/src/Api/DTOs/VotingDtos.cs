using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

public record VoteRequest([Required] IReadOnlyList<Guid> RankedOptionIds);

public record ParticipationResponse(bool HasVoted, DateTimeOffset? SubmittedAt);

public record VoteConfirmationResponse(Guid VotingRoundId, DateTimeOffset SubmittedAt);

public record ParticipationHistoryItem(
    Guid VotingRoundId,
    int EditionYear,
    string EditionName,
    string CategoryName,
    string Type,
    DateTimeOffset SubmittedAt);

public record ElectionStatsResponse(Guid VotingRoundId, int TotalParticipants);