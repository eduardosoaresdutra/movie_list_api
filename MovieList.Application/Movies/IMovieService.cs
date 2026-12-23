using MovieList.Domain;

namespace MovieList.Application.Movies;

public sealed record NewMovie(string Title, string? Description, Genre Genre, byte[]? Image);

public sealed record MovieDetails(
    int Id, string Title, string? Description, Genre Genre, bool HasImage, bool Watched, string AddedBy,
    DateTimeOffset CreatedAt, double? AverageVote, int VoteCount, int? MyVote);

// The first argument is always the signed-in user, who must be in the group.
public interface IMovieService
{
    /// <summary>The group's movies, most wanted first.</summary>
    Task<Result<IReadOnlyList<MovieDetails>>> ListAsync(int userId, int groupId, CancellationToken ct);

    Task<Result<ImageFile>> GetImageAsync(int userId, int groupId, int movieId, CancellationToken ct);
    Task<Result<MovieDetails>> AddAsync(int userId, int groupId, NewMovie movie, CancellationToken ct);
    Task<Result<Done>> VoteAsync(int userId, int groupId, int movieId, int score, CancellationToken ct);
    Task<Result<Done>> SetWatchedAsync(int userId, int groupId, int movieId, bool watched, CancellationToken ct);
    Task<Result<Done>> RemoveAsync(int userId, int groupId, int movieId, CancellationToken ct);
}
