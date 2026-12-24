using MovieList.Application.Ports;
using MovieList.Domain;
using Npgsql;

namespace MovieList.Infrastructure.Persistence;

public sealed class UserRepository(Database db) : IUserRepository
{
    private const string UniqueEmail = "IX_users_normalized_email";

    private const string SelectUser = """
        SELECT id, username, normalized_username, email, normalized_email, password_hash, failed_sign_ins, locked_until
        FROM users
        """;

    public Task<User?> FindAsync(int id, CancellationToken ct) =>
        db.FindAsync($"{SelectUser} WHERE id = $1", [id], ReadUser, ct);

    public Task<User?> FindByUsernameAsync(string username, CancellationToken ct) =>
        db.FindAsync($"{SelectUser} WHERE normalized_username = $1", [User.Normalize(username)], ReadUser, ct);

    public Task<User?> FindByEmailAsync(string email, CancellationToken ct) =>
        db.FindAsync($"{SelectUser} WHERE normalized_email = $1", [User.Normalize(email)], ReadUser, ct);

    public async Task<AddUserResult> TryAddAsync(User user, CancellationToken ct)
    {
        try
        {
            user.Id = await db.SingleAsync("CALL add_user($1, $2, $3, $4, $5, NULL)",
                [user.Username, user.NormalizedUsername, user.Email, user.NormalizedEmail, user.PasswordHash],
                row => row.GetInt32(0), ct);
            return AddUserResult.Added;
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return e.ConstraintName == UniqueEmail ? AddUserResult.EmailTaken : AddUserResult.UsernameTaken;
        }
    }

    public Task SaveLockoutAsync(User user, CancellationToken ct) =>
        db.ExecuteAsync("CALL save_lockout($1, $2, $3)", [user.Id, user.FailedSignIns, user.LockedUntil], ct);

    private static User ReadUser(NpgsqlDataReader row) => new()
    {
        Id = row.GetInt32(0),
        Username = row.GetString(1),
        NormalizedUsername = row.GetString(2),
        Email = row.GetString(3),
        NormalizedEmail = row.GetString(4),
        PasswordHash = row.GetString(5),
        FailedSignIns = row.GetInt32(6),
        LockedUntil = row.IsDBNull(7) ? null : row.GetFieldValue<DateTimeOffset>(7),
    };
}
