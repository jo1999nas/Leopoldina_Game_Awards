namespace Api.Models;

public class CategoryAward
{
    public Guid Id { get; set; }
    public Guid AwardEditionId { get; set; }
    public Guid CategoryId { get; set; }

    public AwardEdition AwardEdition { get; set; } = null!;
    public Category Category { get; set; } = null!;
    public ICollection<VotingRound> VotingRounds { get; set; } = [];
}