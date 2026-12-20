namespace Api.Models;

public class Genre
{
    public Guid Id { get; set; }
    public required string Name { get; set; }

    public ICollection<Game> Games { get; set; } = [];
    public ICollection<Category> Categories { get; set; } = [];
}