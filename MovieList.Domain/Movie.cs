namespace MovieList.Domain;

public enum Genre
{
    Action, Adventure, Animation, Comedy, Crime, Documentary, Drama, Family, Fantasy, Horror,
    Musical, Mystery, Romance, SciFi, Thriller, War, Western, Other,
}

public class Movie
{
    public const int LowestVote = 0;
    public const int HighestVote = 5;

    public int Id { get; set; }
    public int GroupId { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public Genre Genre { get; set; }
    public bool Watched { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int AddedById { get; set; }
    public User AddedBy { get; set; } = null!;
    public List<Vote> Votes { get; } = [];

    // Null when the movie has no image. The image itself is only loaded when someone asks for it.
    public string? ImageType { get; private set; }
    public MovieImage? Image { get; private set; }

    public double? AverageVote => Votes.Count == 0 ? null : Votes.Average(v => v.Score);

    public void SetImage(ImageFile file) =>
        (ImageType, Image) = (file.ContentType, new MovieImage { Content = file.Content });

    public static bool IsValidVote(int score) => score is >= LowestVote and <= HighestVote;

    // Most wanted first: the highest average vote, and between equals the one with more votes.
    // Movies without votes come after those, and watched movies come last.
    public static IEnumerable<Movie> MostWantedFirst(IEnumerable<Movie> movies) => movies
        .OrderBy(m => m.Watched)
        .ThenByDescending(m => m.AverageVote ?? -1)
        .ThenByDescending(m => m.Votes.Count)
        .ThenByDescending(m => m.Id);
}

// How much one person wants to watch a movie, from 0 to 5.
public class Vote
{
    public int MovieId { get; set; }
    public int UserId { get; set; }
    public int Score { get; set; }
}

public class MovieImage
{
    public int MovieId { get; set; }
    public required byte[] Content { get; set; }
}
