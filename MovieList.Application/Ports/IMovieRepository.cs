using MovieList.Domain;

namespace MovieList.Application.Ports;

public interface IMovieRepository
{
    Task<List<Movie>> ListAsync(CancellationToken ct);
    Task AddAsync(Movie movie, CancellationToken ct);

    /// <summary>Returns false when the movie does not exist.</summary>
    Task<bool> SetWatchedAsync(int id, bool watched, CancellationToken ct);

    /// <summary>Returns false when the movie does not exist.</summary>
    Task<bool> RemoveAsync(int id, CancellationToken ct);
}
