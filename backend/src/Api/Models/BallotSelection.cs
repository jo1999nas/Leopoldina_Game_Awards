namespace Api.Models;

public class BallotSelection
{
    public Guid BallotId { get; set; }
    public Guid VotingRoundId { get; set; }
    public Guid RoundOptionId { get; set; }
    public short Rank { get; set; }

    public Ballot Ballot { get; set; } = null!;
    public RoundOption RoundOption { get; set; } = null!;
}