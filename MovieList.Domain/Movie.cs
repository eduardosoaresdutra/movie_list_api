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

    private string? _imageType;

    public int Id { get; set; }
    public int GroupId { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public Genre Genre { get; set; }
    public bool Watched { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int AddedById { get; set; }
    public required string AddedBy { get; set; }
    public List<Vote> Votes { get; } = [];

    // Null when the movie has no image.
    public string? ImageType { get => _imageType; init => _imageType = value; }

    // Only there while the movie is being added. A saved image is loaded when someone asks for it.
    public ImageFile? Image { get; private set; }

    public double? AverageVote => Votes.Count == 0 ? null : Votes.Average(v => v.Score);

    public void SetImage(ImageFile file) =>
        (_imageType, Image) = (file.ContentType, file);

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
    public int UserId { get; set; }
    public int Score { get; set; }
}
