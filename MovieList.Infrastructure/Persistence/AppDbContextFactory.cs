using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MovieList.Infrastructure.Persistence;

// `dotnet ef` uses this, so migrations run over Neon's direct connection.
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        NeonConnection.LoadEnvFile();
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(NeonConnection.FromEnvironment("DATABASE_URL_UNPOOLED"))
            .Options);
    }
}
