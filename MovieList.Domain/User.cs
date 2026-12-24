namespace MovieList.Domain;

public class User
{
    public const int MaxFailedSignIns = 5;
    public static readonly TimeSpan LockoutTime = TimeSpan.FromMinutes(15);

    private int _failedSignIns;
    private DateTimeOffset? _lockedUntil;

    public int Id { get; set; }
    public required string Username { get; set; }
    public required string NormalizedUsername { get; set; }
    public required string Email { get; set; }
    public required string NormalizedEmail { get; set; }
    public string PasswordHash { get; set; } = "";

    // Filled in when a saved user is loaded. After that, only the two methods below change them.
    public int FailedSignIns { get => _failedSignIns; init => _failedSignIns = value; }
    public DateTimeOffset? LockedUntil { get => _lockedUntil; init => _lockedUntil = value; }

    // Usernames and emails are each unique without regard to upper and lower case.
    public static string Normalize(string name) => name.ToUpperInvariant();

    public bool IsLocked(DateTimeOffset now) => LockedUntil > now;

    // Too many wrong passwords in a row lock the account for a while, so nobody can keep guessing.
    public void RecordFailedSignIn(DateTimeOffset now)
    {
        if (++_failedSignIns < MaxFailedSignIns) return;
        _failedSignIns = 0;
        _lockedUntil = now + LockoutTime;
    }

    public void RecordSignIn()
    {
        _failedSignIns = 0;
        _lockedUntil = null;
    }
}
