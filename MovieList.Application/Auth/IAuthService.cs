namespace MovieList.Application.Auth;

public sealed record SignedIn(string Username, string Token);

public sealed record CurrentUser(string Username);

public interface IAuthService
{
    Task<Result<SignedIn>> RegisterAsync(string email, string username, string password, CancellationToken ct);
    Task<Result<SignedIn>> LoginAsync(string email, string password, CancellationToken ct);
    Task<Result<CurrentUser>> GetCurrentUserAsync(int userId, CancellationToken ct);
}
