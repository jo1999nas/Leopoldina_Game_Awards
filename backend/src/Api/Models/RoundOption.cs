namespace Api.Models;

public class RoundOption
{
    public Guid Id { get; set; }
    public Guid VotingRoundId { get; set; }
    public Guid GameId { get; set; }

    public VotingRound VotingRound { get; set; } = null!;
    public Game Game { get; set; } = null!;
}