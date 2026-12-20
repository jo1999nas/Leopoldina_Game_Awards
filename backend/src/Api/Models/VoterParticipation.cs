namespace Api.Models;

public class VoterParticipation
{
    public Guid Id { get; set; }
    public Guid VotingRoundId { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }

    public VotingRound VotingRound { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}