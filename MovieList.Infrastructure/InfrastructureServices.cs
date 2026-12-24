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
        services.AddNpgsqlDataSource(NeonConnection.FromEnvironment("DATABASE_URL"));
        services.AddSingleton<Database>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IMovieRepository, MovieRepository>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenIssuer>(tokens);
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
