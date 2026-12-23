namespace MovieList.Application.Auth;

public sealed record SignedIn(string Username, string Token);

public interface IAuthService
{
    Task<Result<SignedIn>> RegisterAsync(string username, string password, CancellationToken ct);
    Task<Result<SignedIn>> LoginAsync(string username, string password, CancellationToken ct);
}
