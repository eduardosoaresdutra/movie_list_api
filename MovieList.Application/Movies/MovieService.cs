using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.Application.Movies;

public sealed class MovieService(IMovieRepository movies, IUserRepository users) : IMovieService
{
    private static readonly Error NotFound = new(ErrorKind.NotFound, "That movie is no longer on the list.");

    public async Task<IReadOnlyList<MovieDetails>> ListAsync(CancellationToken ct) =>
        [.. (await movies.ListAsync(ct)).Select(ToDetails)];

    public async Task<Result<MovieDetails>> AddAsync(int userId, string title, CancellationToken ct)
    {
        var user = await users.FindAsync(userId, ct);
        if (user is null) return new Error(ErrorKind.Unauthorized, "Sign in again.");

        var movie = new Movie { Title = title.Trim(), AddedBy = user };
        await movies.AddAsync(movie, ct);
        return ToDetails(movie);
    }

    public async Task<Result<Done>> SetWatchedAsync(int movieId, bool watched, CancellationToken ct) =>
        await movies.SetWatchedAsync(movieId, watched, ct) ? new Done() : NotFound;

    public async Task<Result<Done>> RemoveAsync(int movieId, CancellationToken ct) =>
        await movies.RemoveAsync(movieId, ct) ? new Done() : NotFound;

    private static MovieDetails ToDetails(Movie movie) =>
        new(movie.Id, movie.Title, movie.Watched, movie.AddedBy.Username, movie.CreatedAt);
}
