using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using MovieList.Application.Auth;
using MovieList.Application.Movies;
using MovieList.Domain;
using MovieList.Infrastructure.Security;

namespace MovieList.UnitTests;

// Runs the real HTTP pipeline with mocked use cases, so no test reaches a database.
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private const string SigningKey = "a signing key that only the tests use";

    public Mock<IAuthService> Auth { get; } = new();
    public Mock<IMovieService> Movies { get; } = new();

    static ApiFactory()
    {
        // Set before Program loads .env.local, which never replaces a value that is already set.
        Environment.SetEnvironmentVariable("JWT_SIGNING_KEY", SigningKey);
        Environment.SetEnvironmentVariable("DATABASE_URL", "postgresql://nobody:none@localhost:1/none");
    }

    public static string TokenFor(int userId) => new JwtTokens(SigningKey).Issue(
        new User { Id = userId, Username = "Dana", NormalizedUsername = "DANA" });

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseEnvironment("Production").ConfigureTestServices(services => services
            .AddSingleton(Auth.Object)
            .AddSingleton(Movies.Object));
}
