using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using MovieList.Application.Auth;

namespace MovieList.Api;

public record RegisterRequest(
    [Required, StringLength(40, MinimumLength = 2), RegularExpression(@"^[\p{L}\p{N}_.\-]+$",
        ErrorMessage = "Use only letters, numbers, dots, dashes and underscores.")] string Username,
    [Required, StringLength(128, MinimumLength = 8)] string Password);

public record LoginRequest(
    [Required, StringLength(40)] string Username,
    [Required, StringLength(128)] string Password);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth").AllowAnonymous();

        auth.MapPost("/register", Register).WithSummary("Create an account and get a token");
        auth.MapPost("/login", Login).WithSummary("Sign in and get a token");
    }

    private static async Task<Results<Ok<SignedIn>, ProblemHttpResult>> Register(
        RegisterRequest request, IAuthService auth, CancellationToken ct)
    {
        var result = await auth.RegisterAsync(request.Username, request.Password, ct);
        return result.Error is { } error ? error.ToProblem() : TypedResults.Ok(result.Value);
    }

    private static async Task<Results<Ok<SignedIn>, ProblemHttpResult>> Login(
        LoginRequest request, IAuthService auth, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request.Username, request.Password, ct);
        return result.Error is { } error ? error.ToProblem() : TypedResults.Ok(result.Value);
    }
}
