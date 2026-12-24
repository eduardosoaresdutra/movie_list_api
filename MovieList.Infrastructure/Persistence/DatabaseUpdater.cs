using System.Reflection;
using Npgsql;

namespace MovieList.Infrastructure.Persistence;

public sealed record SqlFile(string Name, string Sql);

// Brings a database up to date with the files in the Sql folder, which are built into this assembly.
public static class DatabaseUpdater
{
    // Each of these runs once per database, in order of name.
    public static IReadOnlyList<SqlFile> Changes { get; } = FilesIn("Changes");

    // These run on every update. They only hold CREATE OR REPLACE statements, so the last version always wins.
    public static IReadOnlyList<SqlFile> Procedures { get; } = FilesIn("Procedures");

    /// <summary>Applies everything or, when something fails, nothing. Returns the names of the new changes.</summary>
    public static async Task<IReadOnlyList<string>> UpdateAsync(string connectionString, CancellationToken ct = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        await RunAsync("""
            CREATE TABLE IF NOT EXISTS schema_changes (
                name text PRIMARY KEY,
                applied_at timestamptz NOT NULL DEFAULT now()
            )
            """);

        var added = new List<string>();
        foreach (var change in Changes)
        {
            if (await RunAsync("INSERT INTO schema_changes (name) VALUES ($1) ON CONFLICT DO NOTHING", change.Name) == 0) continue;
            await RunAsync(change.Sql);
            added.Add(change.Name);
        }

        foreach (var file in Procedures) await RunAsync(file.Sql);

        await transaction.CommitAsync(ct);
        return added;

        async Task<int> RunAsync(string sql, params string[] values)
        {
            await using var command = new NpgsqlCommand(sql, connection, transaction);
            foreach (var value in values) command.Parameters.Add(new NpgsqlParameter { Value = value });
            return await command.ExecuteNonQueryAsync(ct);
        }
    }

    private static SqlFile[] FilesIn(string folder)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var prefix = $"{typeof(DatabaseUpdater).Namespace}.Sql.{folder}.";
        return [.. assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(name =>
            {
                using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
                return new SqlFile(name[prefix.Length..], reader.ReadToEnd());
            })];
    }
}
