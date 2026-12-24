using Npgsql;

namespace MovieList.Infrastructure.Persistence;

public static class NeonConnection
{
    // Loads the env file that the Neon CLI writes in the project root. ENV_FILE picks another one,
    // which is how the run profiles choose their database.
    // Variables that are already set (for example on a host) win over the file.
    public static void LoadEnvFile()
    {
        var files = FindEnvFiles(Directory.GetCurrentDirectory(), Environment.GetEnvironmentVariable("ENV_FILE"));
        if (files.Length > 0) DotNetEnv.Env.NoClobber().LoadMulti(files);
    }

    // Looks in the folder, then in the ones above it.
    public static string[] FindEnvFiles(string folder, string? chosen)
    {
        string[] names = string.IsNullOrEmpty(chosen) ? [".env.local", ".env"] : [chosen];
        for (var dir = new DirectoryInfo(folder); dir is not null; dir = dir.Parent)
        {
            string[] files = [.. names.Select(name => Path.Combine(dir.FullName, name)).Where(File.Exists)];
            if (files.Length > 0) return files;
        }

        // Falling back to another file here could connect a dev run to production.
        if (!string.IsNullOrEmpty(chosen))
            throw new FileNotFoundException($"{chosen} does not exist. The README explains how to create it.");
        return [];
    }

    // The app uses the pooled DATABASE_URL. Database updates use DATABASE_URL_UNPOOLED.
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
