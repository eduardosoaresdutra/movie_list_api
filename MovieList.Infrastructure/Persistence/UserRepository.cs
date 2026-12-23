using Microsoft.EntityFrameworkCore;
using MovieList.Application.Ports;
using MovieList.Domain;
using Npgsql;

namespace MovieList.Infrastructure.Persistence;

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> FindAsync(int id, CancellationToken ct) => db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> FindByUsernameAsync(string username, CancellationToken ct)
    {
        var normalized = User.Normalize(username);
        return db.Users.SingleOrDefaultAsync(u => u.NormalizedUsername == normalized, ct);
    }

    public async Task<bool> TryAddAsync(User user, CancellationToken ct)
    {
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    // The context tracks the users it loads, so it already knows what changed.
    public Task SaveAsync(User user, CancellationToken ct) => db.SaveChangesAsync(ct);
}
