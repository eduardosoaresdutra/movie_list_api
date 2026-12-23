using Microsoft.EntityFrameworkCore;
using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.Infrastructure.Persistence;

public sealed class MovieRepository(AppDbContext db) : IMovieRepository
{
    public Task<List<Movie>> ListAsync(CancellationToken ct) =>
        db.Movies.AsNoTracking().Include(m => m.AddedBy)
            .OrderBy(m => m.Watched).ThenByDescending(m => m.Id)
            .ToListAsync(ct);

    public Task AddAsync(Movie movie, CancellationToken ct)
    {
        db.Movies.Add(movie);
        return db.SaveChangesAsync(ct);
    }

    public async Task<bool> SetWatchedAsync(int id, bool watched, CancellationToken ct) =>
        await db.Movies.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Watched, watched), ct) > 0;

    public async Task<bool> RemoveAsync(int id, CancellationToken ct) =>
        await db.Movies.Where(m => m.Id == id).ExecuteDeleteAsync(ct) > 0;
}
