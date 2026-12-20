namespace Api.Models;

public class Ballot
{
    public Guid Id { get; set; }
    public Guid VotingRoundId { get; set; }

    public VotingRound VotingRound { get; set; } = null!;
    public ICollection<BallotSelection> Selections { get; set; } = [];
}