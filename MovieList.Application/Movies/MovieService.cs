using MovieList.Application.Groups;
using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.Application.Movies;

public sealed class MovieService(IMovieRepository movies, IGroupRepository groups, IUserRepository users) : IMovieService
{
    private static readonly Error MovieNotFound = new(ErrorKind.NotFound, "That movie is no longer on the list.");

    public async Task<Result<IReadOnlyList<MovieDetails>>> ListAsync(int userId, int groupId, CancellationToken ct)
    {
        if (!await groups.IsMemberAsync(groupId, userId, ct)) return GroupService.GroupNotFound;

        return Movie.MostWantedFirst(await movies.ListAsync(groupId, ct))
            .Select(m => ToDetails(m, userId))
            .ToArray();
    }

    public async Task<Result<ImageFile>> GetImageAsync(int userId, int groupId, int movieId, CancellationToken ct)
    {
        if (!await groups.IsMemberAsync(groupId, userId, ct)) return GroupService.GroupNotFound;

        var image = await movies.FindImageAsync(groupId, movieId, ct);
        return image is null ? new Error(ErrorKind.NotFound, "That movie has no image.") : image;
    }

    public async Task<Result<MovieDetails>> AddAsync(int userId, int groupId, NewMovie movie, CancellationToken ct)
    {
        if (!await groups.IsMemberAsync(groupId, userId, ct)) return GroupService.GroupNotFound;

        var added = new Movie
        {
            GroupId = groupId,
            Title = movie.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(movie.Description) ? null : movie.Description.Trim(),
            Genre = movie.Genre,
            AddedById = userId,
            AddedBy = (await users.FindAsync(userId, ct))!.Username,
        };

        if (movie.Image is { } bytes)
        {
            if (bytes.Length > ImageFile.MaxBytes) return new Error(ErrorKind.Invalid, "That image is too big. The limit is 2 MB.");
            if (ImageFile.FromBytes(bytes) is not { } image) return new Error(ErrorKind.Invalid, "Use a JPEG, PNG, WebP or GIF image.");
            added.SetImage(image);
        }

        await movies.AddAsync(added, ct);
        return ToDetails(added, userId);
    }

    public Task<Result<Done>> VoteAsync(int userId, int groupId, int movieId, int score, CancellationToken ct) =>
        Movie.IsValidVote(score)
            ? ChangeAsync(userId, groupId, () => movies.SetVoteAsync(groupId, movieId, userId, score, ct), ct)
            : Task.FromResult<Result<Done>>(new Error(ErrorKind.Invalid, "Vote with a number from 0 to 5."));

    public Task<Result<Done>> SetWatchedAsync(int userId, int groupId, int movieId, bool watched, CancellationToken ct) =>
        ChangeAsync(userId, groupId, () => movies.SetWatchedAsync(groupId, movieId, watched, ct), ct);

    public Task<Result<Done>> RemoveAsync(int userId, int groupId, int movieId, CancellationToken ct) =>
        ChangeAsync(userId, groupId, () => movies.RemoveAsync(groupId, movieId, ct), ct);

    private async Task<Result<Done>> ChangeAsync(int userId, int groupId, Func<Task<bool>> change, CancellationToken ct)
    {
        if (!await groups.IsMemberAsync(groupId, userId, ct)) return GroupService.GroupNotFound;
        return await change() ? new Done() : MovieNotFound;
    }

    private static MovieDetails ToDetails(Movie movie, int userId) => new(
        movie.Id, movie.Title, movie.Description, movie.Genre, movie.ImageType is not null, movie.Watched,
        movie.AddedBy, movie.CreatedAt, movie.AverageVote, movie.Votes.Count,
        movie.Votes.SingleOrDefault(v => v.UserId == userId)?.Score);
}
