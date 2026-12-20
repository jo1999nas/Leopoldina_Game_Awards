using System.ComponentModel.DataAnnotations;

namespace Api.DTOs;

public record VoteRequest([Required] IReadOnlyList<Guid> RankedOptionIds);

public record ParticipationResponse(bool HasVoted, DateTimeOffset? SubmittedAt);

public record VoteConfirmationResponse(Guid VotingRoundId, DateTimeOffset SubmittedAt);