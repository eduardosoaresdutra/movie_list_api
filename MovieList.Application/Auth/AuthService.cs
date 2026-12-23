using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.Application.Auth;

public sealed class AuthService(IUserRepository users, IPasswordHasher hasher, ITokenIssuer tokens) : IAuthService
{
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
        if (user is null || !hasher.Verify(user.PasswordHash, password))
            return new Error(ErrorKind.Unauthorized, "Wrong username or password.");

        return new SignedIn(user.Username, tokens.Issue(user));
    }
}
