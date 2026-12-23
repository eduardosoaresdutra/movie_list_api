using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieList.Api.Data;
using Npgsql;

namespace MovieList.Api.Auth;

public record RegisterRequest(
    [Required, StringLength(40, MinimumLength = 2), RegularExpression(@"^[\p{L}\p{N}_.\-]+$",
        ErrorMessage = "Use only letters, numbers, dots, dashes and underscores.")] string Username,
    [Required, StringLength(128, MinimumLength = 8)] string Password);

public record LoginRequest(
    [Required, StringLength(40)] string Username,
    [Required, StringLength(128)] string Password);

public record AuthResponse(string Username, string Token);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth").AllowAnonymous();

        auth.MapPost("/register", Register).WithSummary("Create an account and get a token");
        auth.MapPost("/login", Login).WithSummary("Sign in and get a token");
    }

    private static async Task<Results<Ok<AuthResponse>, ProblemHttpResult>> Register(
        RegisterRequest request, AppDbContext db, IPasswordHasher<User> hasher, JwtTokens tokens, CancellationToken ct)
    {
        var user = new User
        {
            Username = request.Username,
            NormalizedUsername = request.Username.ToUpperInvariant(),
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return TypedResults.Problem("That username is taken.", statusCode: StatusCodes.Status409Conflict);
        }

        return TypedResults.Ok(new AuthResponse(user.Username, tokens.Create(user)));
    }

    private static async Task<Results<Ok<AuthResponse>, ProblemHttpResult>> Login(
        LoginRequest request, AppDbContext db, IPasswordHasher<User> hasher, JwtTokens tokens, CancellationToken ct)
    {
        var normalized = request.Username.ToUpperInvariant();
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.NormalizedUsername == normalized, ct);

        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return TypedResults.Problem("Wrong username or password.", statusCode: StatusCodes.Status401Unauthorized);
        }

        return TypedResults.Ok(new AuthResponse(user.Username, tokens.Create(user)));
    }
}
