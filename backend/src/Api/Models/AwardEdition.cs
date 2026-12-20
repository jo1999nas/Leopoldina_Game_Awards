namespace Api.Models;

public class AwardEdition
{
    public Guid Id { get; set; }
    public int Year { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<CategoryAward> CategoryAwards { get; set; } = [];
}