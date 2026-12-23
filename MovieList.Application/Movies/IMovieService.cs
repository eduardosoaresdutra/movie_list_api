namespace MovieList.Application.Movies;

public sealed record MovieDetails(int Id, string Title, bool Watched, string AddedBy, DateTimeOffset CreatedAt);

public interface IMovieService
{
    Task<IReadOnlyList<MovieDetails>> ListAsync(CancellationToken ct);
    Task<Result<MovieDetails>> AddAsync(int userId, string title, CancellationToken ct);
    Task<Result<Done>> SetWatchedAsync(int movieId, bool watched, CancellationToken ct);
    Task<Result<Done>> RemoveAsync(int movieId, CancellationToken ct);
}
