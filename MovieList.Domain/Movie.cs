namespace MovieList.Domain;

public class Movie
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public bool Watched { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int AddedById { get; set; }
    public User AddedBy { get; set; } = null!;
}
