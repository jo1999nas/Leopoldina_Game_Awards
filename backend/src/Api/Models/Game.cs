namespace Api.Models;

public class Game
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public int ReleaseYear { get; set; }
    public Guid GenreId { get; set; }
    public bool IsActive { get; set; } = true;

    public Genre Genre { get; set; } = null!;
}