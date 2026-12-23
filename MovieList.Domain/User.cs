namespace MovieList.Domain;

public class User
{
    public const int MaxFailedSignIns = 5;
    public static readonly TimeSpan LockoutTime = TimeSpan.FromMinutes(15);

    public int Id { get; set; }
    public required string Username { get; set; }
    public required string NormalizedUsername { get; set; }
    public string PasswordHash { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public int FailedSignIns { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }

    // Usernames are unique without regard to upper and lower case.
    public static string Normalize(string username) => username.ToUpperInvariant();

    public bool IsLocked(DateTimeOffset now) => LockedUntil > now;

    // Too many wrong passwords in a row lock the account for a while, so nobody can keep guessing.
    public void RecordFailedSignIn(DateTimeOffset now)
    {
        if (++FailedSignIns < MaxFailedSignIns) return;
        FailedSignIns = 0;
        LockedUntil = now + LockoutTime;
    }

    public void RecordSignIn()
    {
        FailedSignIns = 0;
        LockedUntil = null;
    }
}
