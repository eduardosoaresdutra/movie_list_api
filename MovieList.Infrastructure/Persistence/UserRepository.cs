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

    public Task<User?> FindByEmailAsync(string email, CancellationToken ct)
    {
        var normalized = User.Normalize(email);
        return db.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);
    }

    public async Task<AddUserResult> TryAddAsync(User user, CancellationToken ct)
    {
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
            return AddUserResult.Added;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } taken)
        {
            return taken.ConstraintName == AppDbContext.UniqueEmail ? AddUserResult.EmailTaken : AddUserResult.UsernameTaken;
        }
    }

    // The context tracks the users it loads, so it already knows what changed.
    public Task SaveAsync(User user, CancellationToken ct) => db.SaveChangesAsync(ct);
}
