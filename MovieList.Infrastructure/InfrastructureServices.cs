using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MovieList.Application.Ports;
using MovieList.Infrastructure.Persistence;
using MovieList.Infrastructure.Security;

namespace MovieList.Infrastructure;

public static class InfrastructureServices
{
    // Plugs the database and security adapters into the application's ports.
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, JwtTokens tokens)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(
            NeonConnection.FromEnvironment("DATABASE_URL"),
            // Neon suspends an idle database, so the first query after a pause may need a retry.
            npgsql => npgsql.EnableRetryOnFailure()));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IMovieRepository, MovieRepository>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenIssuer>(tokens);
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
