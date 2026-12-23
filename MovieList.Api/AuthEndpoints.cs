using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using MovieList.Application;
using MovieList.Application.Auth;

namespace MovieList.Api;

public record RegisterRequest(
    [Required, StringLength(254), RegularExpression(@"^[^\s@]+@[^\s@.]+(\.[^\s@.]+)+$",
        ErrorMessage = "Enter a full email address, like name@example.com.")] string Email,
    [Required, StringLength(40, MinimumLength = 2), RegularExpression(@"^[\p{L}\p{N}_.\-]+$",
        ErrorMessage = "Use only letters, numbers, dots, dashes and underscores.")] string Username,
    [Required, StringLength(128, MinimumLength = 8)] string Password);

public record LoginRequest(
    [Required, StringLength(254)] string Email,
    [Required, StringLength(128)] string Password);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth");

        auth.MapPost("/register", Register).AllowAnonymous().RequireRateLimiting(AuthRateLimit.Policy)
            .WithSummary("Create an account and sign in");
        auth.MapPost("/login", Login).AllowAnonymous().RequireRateLimiting(AuthRateLimit.Policy)
            .WithSummary("Sign in with an email and password")
            .WithDescription("Sets the session cookie, and returns the same token for clients that send it as a bearer token.");
        auth.MapPost("/logout", Logout).AllowAnonymous().WithSummary("Sign out");
        auth.MapGet("/me", Me).RequireAuthorization().WithSummary("Get the signed-in user");
    }

    private static async Task<Results<Ok<SignedIn>, ProblemHttpResult>> Register(
        RegisterRequest request, IAuthService auth, HttpContext http, CancellationToken ct) =>
        SignIn(await auth.RegisterAsync(request.Email, request.Username, request.Password, ct), http);

    private static async Task<Results<Ok<SignedIn>, ProblemHttpResult>> Login(
        LoginRequest request, IAuthService auth, HttpContext http, CancellationToken ct) =>
        SignIn(await auth.LoginAsync(request.Email, request.Password, ct), http);

    private static Results<Ok<SignedIn>, ProblemHttpResult> SignIn(Result<SignedIn> result, HttpContext http)
    {
        if (result.Error is { } error) return error.ToProblem();
        SessionCookie.Set(http, result.Value.Token);
        return TypedResults.Ok(result.Value);
    }

    private static NoContent Logout(HttpContext http)
    {
        SessionCookie.Clear(http);
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<CurrentUser>, ProblemHttpResult>> Me(
        ClaimsPrincipal principal, IAuthService auth, CancellationToken ct)
    {
        var result = await auth.GetCurrentUserAsync(principal.UserId(), ct);
        return result.Error is { } error ? error.ToProblem() : TypedResults.Ok(result.Value);
    }
}
