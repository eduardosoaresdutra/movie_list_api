using MovieList.Domain;

namespace MovieList.Application.Ports;

public interface IMovieRepository
{
    /// <summary>A group's movies with their votes, in no particular order.</summary>
    Task<List<Movie>> ListAsync(int groupId, CancellationToken ct);

    /// <summary>The image of a movie, or null when the group has no such movie or it has no image.</summary>
    Task<ImageFile?> FindImageAsync(int groupId, int movieId, CancellationToken ct);

    /// <summary>Saves a new movie with its image, and sets its id and creation time.</summary>
    Task AddAsync(Movie movie, CancellationToken ct);

    /// <summary>Saves a vote, replacing the user's earlier one. Returns false when the group has no such movie.</summary>
    Task<bool> SetVoteAsync(int groupId, int movieId, int userId, int score, CancellationToken ct);

    /// <summary>Returns false when the group has no such movie.</summary>
    Task<bool> SetWatchedAsync(int groupId, int movieId, bool watched, CancellationToken ct);

    /// <summary>Returns false when the group has no such movie.</summary>
    Task<bool> RemoveAsync(int groupId, int movieId, CancellationToken ct);
}
