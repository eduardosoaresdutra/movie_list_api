using Microsoft.AspNetCore.Authentication.JwtBearer;
using MovieList.Infrastructure.Security;

namespace MovieList.Api;

// Keeps the JWT in a cookie that scripts on the page cannot read. An injected script
// can steal a token from localStorage, but not from an HttpOnly cookie.
public static class SessionCookie
{
    public const string Name = "movie_list_session";

    public static void Set(HttpContext http, string token) =>
        http.Response.Cookies.Append(Name, token, Options(http, JwtTokens.Lifetime));

    public static void Clear(HttpContext http) => http.Response.Cookies.Delete(Name, Options(http, null));

    // An Authorization header, which Scalar sends, wins over the cookie.
    public static Task ReadToken(MessageReceivedContext context)
    {
        if (!context.Request.Headers.ContainsKey("Authorization")) context.Token = context.Request.Cookies[Name];
        return Task.CompletedTask;
    }

    private static CookieOptions Options(HttpContext http, TimeSpan? maxAge) => new()
    {
        HttpOnly = true,
        // Other sites cannot make the browser send the cookie, which stops cross-site request forgery.
        SameSite = SameSiteMode.Strict,
        // Local development runs on plain http. Anywhere else the cookie needs https.
        Secure = !http.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment(),
        Path = "/api",
        MaxAge = maxAge,
        IsEssential = true,
    };
}
