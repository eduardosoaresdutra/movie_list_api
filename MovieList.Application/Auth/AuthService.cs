using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.Application.Auth;

public sealed class AuthService(IUserRepository users, IPasswordHasher hasher, ITokenIssuer tokens, TimeProvider clock) : IAuthService
{
    private static readonly Error WrongLogin = new(ErrorKind.Unauthorized, "Wrong username or password.");

    public async Task<Result<SignedIn>> RegisterAsync(string username, string password, CancellationToken ct)
    {
        var user = new User
        {
            Username = username,
            NormalizedUsername = User.Normalize(username),
            PasswordHash = hasher.Hash(password),
        };

        if (!await users.TryAddAsync(user, ct)) return new Error(ErrorKind.Conflict, "That username is taken.");
        return new SignedIn(user.Username, tokens.Issue(user));
    }

    public async Task<Result<SignedIn>> LoginAsync(string username, string password, CancellationToken ct)
    {
        var user = await users.FindByUsernameAsync(username, ct);
        if (user?.IsLocked(clock.GetUtcNow()) == true)
            return new Error(ErrorKind.TooManyAttempts, "Too many wrong passwords. Wait 15 minutes, then try again.");

        var correct = hasher.Verify(user?.PasswordHash, password);
        if (user is null) return WrongLogin;

        if (!correct)
        {
            user.RecordFailedSignIn(clock.GetUtcNow());
            await users.SaveAsync(user, ct);
            return WrongLogin;
        }

        user.RecordSignIn();
        await users.SaveAsync(user, ct);
        return new SignedIn(user.Username, tokens.Issue(user));
    }

    public async Task<Result<CurrentUser>> GetCurrentUserAsync(int userId, CancellationToken ct)
    {
        var user = await users.FindAsync(userId, ct);
        return user is null ? new Error(ErrorKind.Unauthorized, "Sign in again.") : new CurrentUser(user.Username);
    }
}
