namespace Api.Models;

public enum RoundType
{
    Nomination,
    Final
}

public enum RoundStatus
{
    Scheduled,
    Tallied,
    Published,
    Voided
}

public enum EffectiveRoundStatus
{
    Scheduled,
    Open,
    Closed,
    Tallied,
    Published,
    Voided
}

public class VotingRound
{
    public Guid Id { get; set; }
    public Guid CategoryAwardId { get; set; }
    public RoundType Type { get; set; }
    public DateTimeOffset? OpensAt { get; set; }
    public DateTimeOffset? ClosesAt { get; set; }
    public RoundStatus Status { get; set; } = RoundStatus.Scheduled;
    public DateTimeOffset? TalliedAt { get; set; }
    public DateTimeOffset? ResultsPublishedAt { get; set; }

    public CategoryAward CategoryAward { get; set; } = null!;
    public ICollection<RoundOption> Options { get; set; } = [];

    public EffectiveRoundStatus GetEffectiveStatus(DateTimeOffset now) => Status switch
    {
        RoundStatus.Tallied => EffectiveRoundStatus.Tallied,
        RoundStatus.Published => EffectiveRoundStatus.Published,
        RoundStatus.Voided => EffectiveRoundStatus.Voided,
        RoundStatus.Scheduled when OpensAt is null || ClosesAt is null => EffectiveRoundStatus.Scheduled,
        RoundStatus.Scheduled when now < OpensAt => EffectiveRoundStatus.Scheduled,
        RoundStatus.Scheduled when now < ClosesAt => EffectiveRoundStatus.Open,
        _ => EffectiveRoundStatus.Closed
    };
}