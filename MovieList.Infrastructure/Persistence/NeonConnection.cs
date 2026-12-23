using Npgsql;

namespace MovieList.Infrastructure.Persistence;

public static class NeonConnection
{
    // Loads the env file that `neon deploy` writes in the project root.
    // Variables that are already set (for example on a host) win over the file.
    public static void LoadEnvFile()
    {
        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        {
            var files = new[] { ".env.local", ".env" }
                .Select(name => Path.Combine(dir.FullName, name))
                .Where(File.Exists)
                .ToArray();

            if (files.Length == 0) continue;

            DotNetEnv.Env.NoClobber().LoadMulti(files);
            return;
        }
    }

    // The app uses the pooled DATABASE_URL. Migrations use DATABASE_URL_UNPOOLED.
    public static string FromEnvironment(string variable)
    {
        var url = Environment.GetEnvironmentVariable(variable)
            ?? throw new InvalidOperationException($"{variable} is not set. Run `neon env pull` in the project root.");
        return ToNpgsql(url);
    }

    // Npgsql takes keyword connection strings, not postgresql:// URLs.
    private static string ToNpgsql(string url)
    {
        var uri = new Uri(url);
        var userInfo = uri.UserInfo.Split(':', 2);
        return new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = Uri.UnescapeDataString(userInfo[1]),
            SslMode = SslMode.VerifyFull,
            ChannelBinding = ChannelBinding.Require,
            // Neon's pooler runs PgBouncer in transaction mode, where resetting
            // session state on close has no meaning.
            NoResetOnClose = uri.Host.Contains("-pooler"),
        }.ConnectionString;
    }
}
