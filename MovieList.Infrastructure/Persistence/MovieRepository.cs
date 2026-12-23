using Microsoft.EntityFrameworkCore;
using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.Infrastructure.Persistence;

public sealed class MovieRepository(AppDbContext db) : IMovieRepository
{
    public Task<List<Movie>> ListAsync(int groupId, CancellationToken ct) =>
        db.Movies.AsNoTracking().Include(m => m.AddedBy).Include(m => m.Votes)
            .Where(m => m.GroupId == groupId)
            .ToListAsync(ct);

    public Task<ImageFile?> FindImageAsync(int groupId, int movieId, CancellationToken ct) =>
        InGroup(groupId, movieId)
            .Where(m => m.ImageType != null)
            .Select(m => new ImageFile(m.ImageType!, m.Image!.Content))
            .SingleOrDefaultAsync(ct);

    public Task AddAsync(Movie movie, CancellationToken ct)
    {
        db.Movies.Add(movie);
        return db.SaveChangesAsync(ct);
    }

    // One statement, so two votes at the same moment cannot collide.
    public async Task<bool> SetVoteAsync(int groupId, int movieId, int userId, int score, CancellationToken ct) =>
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO votes (movie_id, user_id, score)
            SELECT id, {userId}, {score} FROM movies WHERE id = {movieId} AND group_id = {groupId}
            ON CONFLICT (movie_id, user_id) DO UPDATE SET score = excluded.score
            """, ct) > 0;

    public async Task<bool> SetWatchedAsync(int groupId, int movieId, bool watched, CancellationToken ct) =>
        await InGroup(groupId, movieId).ExecuteUpdateAsync(s => s.SetProperty(m => m.Watched, watched), ct) > 0;

    public async Task<bool> RemoveAsync(int groupId, int movieId, CancellationToken ct) =>
        await InGroup(groupId, movieId).ExecuteDeleteAsync(ct) > 0;

    private IQueryable<Movie> InGroup(int groupId, int movieId) =>
        db.Movies.Where(m => m.Id == movieId && m.GroupId == groupId);
}
