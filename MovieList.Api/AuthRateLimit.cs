using System.Threading.RateLimiting;

namespace MovieList.Api;

public static class AuthRateLimit
{
    public const string Policy = "auth";
    public const int PerMinute = 20;

    // Limits how fast one address can try passwords or create accounts.
    public static IServiceCollection AddAuthRateLimit(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, _) => await TypedResults
                .Problem("Too many attempts. Wait a minute, then try again.", statusCode: StatusCodes.Status429TooManyRequests)
                .ExecuteAsync(context.HttpContext);
            options.AddPolicy(Policy, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = PerMinute, Window = TimeSpan.FromMinutes(1) }));
        });
}
