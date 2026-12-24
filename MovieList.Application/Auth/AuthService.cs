using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.Application.Auth;

public sealed class AuthService(IUserRepository users, IPasswordHasher hasher, ITokenIssuer tokens, TimeProvider clock) : IAuthService
{
    private static readonly Error WrongLogin = new(ErrorKind.Unauthorized, "Wrong email or password.");

    public async Task<Result<SignedIn>> RegisterAsync(string email, string username, string password, CancellationToken ct)
    {
        var user = new User
        {
            Username = username,
            NormalizedUsername = User.Normalize(username),
            Email = email,
            NormalizedEmail = User.Normalize(email),
            PasswordHash = hasher.Hash(password),
        };

        return await users.TryAddAsync(user, ct) switch
        {
            AddUserResult.EmailTaken => new Error(ErrorKind.Conflict, "That email already has an account. Sign in instead."),
            AddUserResult.UsernameTaken => new Error(ErrorKind.Conflict, "That username is taken."),
            _ => new SignedIn(user.Username, tokens.Issue(user)),
        };
    }

    public async Task<Result<SignedIn>> LoginAsync(string email, string password, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(email, ct);
        if (user?.IsLocked(clock.GetUtcNow()) == true)
            return new Error(ErrorKind.TooManyAttempts, "Too many wrong passwords. Wait 15 minutes, then try again.");

        var correct = hasher.Verify(user?.PasswordHash, password);
        if (user is null) return WrongLogin;

        if (!correct)
        {
            user.RecordFailedSignIn(clock.GetUtcNow());
            await users.SaveLockoutAsync(user, ct);
            return WrongLogin;
        }

        user.RecordSignIn();
        await users.SaveLockoutAsync(user, ct);
        return new SignedIn(user.Username, tokens.Issue(user));
    }

    public async Task<Result<CurrentUser>> GetCurrentUserAsync(int userId, CancellationToken ct)
    {
        var user = await users.FindAsync(userId, ct);
        return user is null ? new Error(ErrorKind.Unauthorized, "Sign in again.") : new CurrentUser(user.Username);
    }
}
