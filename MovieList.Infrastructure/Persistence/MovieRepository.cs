using MovieList.Application.Ports;
using MovieList.Domain;
using Npgsql;

namespace MovieList.Infrastructure.Persistence;

public sealed class MovieRepository(Database db) : IMovieRepository
{
    public Task<List<Movie>> ListAsync(int groupId, CancellationToken ct) =>
        db.ListAsync("""
            SELECT m.id, m.group_id, m.title, m.description, m.genre, m.image_type, m.watched, m.created_at,
                m.added_by_id, u.username,
                ARRAY(SELECT user_id FROM votes WHERE movie_id = m.id ORDER BY user_id),
                ARRAY(SELECT score FROM votes WHERE movie_id = m.id ORDER BY user_id)
            FROM movies m
            JOIN users u ON u.id = m.added_by_id
            WHERE m.group_id = $1
            """, [groupId], ReadMovie, ct);

    public Task<ImageFile?> FindImageAsync(int groupId, int movieId, CancellationToken ct) =>
        db.FindAsync("""
            SELECT m.image_type, i.content
            FROM movies m
            JOIN movie_images i ON i.movie_id = m.id
            WHERE m.id = $1 AND m.group_id = $2
            """, [movieId, groupId], row => new ImageFile(row.GetString(0), row.GetFieldValue<byte[]>(1)), ct);

    public async Task AddAsync(Movie movie, CancellationToken ct) =>
        (movie.Id, movie.CreatedAt) = await db.SingleAsync("CALL add_movie($1, $2, $3, $4, $5, $6, $7, NULL, NULL)",
            [movie.GroupId, movie.Title, movie.Description, movie.Genre.ToString(), movie.AddedById, movie.ImageType, movie.Image?.Content],
            row => (row.GetInt32(0), row.GetFieldValue<DateTimeOffset>(1)), ct);

    public Task<bool> SetVoteAsync(int groupId, int movieId, int userId, int score, CancellationToken ct) =>
        db.SingleAsync("CALL set_vote($1, $2, $3, $4, NULL)", [groupId, movieId, userId, score], row => row.GetBoolean(0), ct);

    public Task<bool> SetWatchedAsync(int groupId, int movieId, bool watched, CancellationToken ct) =>
        db.SingleAsync("CALL set_watched($1, $2, $3, NULL)", [groupId, movieId, watched], row => row.GetBoolean(0), ct);

    public Task<bool> RemoveAsync(int groupId, int movieId, CancellationToken ct) =>
        db.SingleAsync("CALL remove_movie($1, $2, NULL)", [groupId, movieId], row => row.GetBoolean(0), ct);

    private static Movie ReadMovie(NpgsqlDataReader row)
    {
        var movie = new Movie
        {
            Id = row.GetInt32(0),
            GroupId = row.GetInt32(1),
            Title = row.GetString(2),
            Description = row.IsDBNull(3) ? null : row.GetString(3),
            Genre = Enum.Parse<Genre>(row.GetString(4)),
            ImageType = row.IsDBNull(5) ? null : row.GetString(5),
            Watched = row.GetBoolean(6),
            CreatedAt = row.GetFieldValue<DateTimeOffset>(7),
            AddedById = row.GetInt32(8),
            AddedBy = row.GetString(9),
        };
        var voters = row.GetFieldValue<int[]>(10);
        var scores = row.GetFieldValue<int[]>(11);
        movie.Votes.AddRange(voters.Zip(scores, (userId, score) => new Vote { UserId = userId, Score = score }));
        return movie;
    }
}
