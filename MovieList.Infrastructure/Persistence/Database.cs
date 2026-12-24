using Npgsql;

namespace MovieList.Infrastructure.Persistence;

// Runs SQL on Postgres. Values travel apart from the SQL, which refers to them as $1, $2 and so on,
// so nothing that people type can run as SQL.
public sealed class Database(NpgsqlDataSource source)
{
    // For statements that give back no row.
    public Task ExecuteAsync(string sql, object?[] values, CancellationToken ct) =>
        ListAsync(sql, values, _ => 0, ct);

    // For statements that always give back one row, such as a procedure with OUT parameters.
    public async Task<T> SingleAsync<T>(string sql, object?[] values, Func<NpgsqlDataReader, T> read, CancellationToken ct) =>
        (await ListAsync(sql, values, read, ct)).Single();

    public async Task<T?> FindAsync<T>(string sql, object?[] values, Func<NpgsqlDataReader, T> read, CancellationToken ct)
        where T : class =>
        (await ListAsync(sql, values, read, ct)).SingleOrDefault();

    public Task<List<T>> ListAsync<T>(string sql, object?[] values, Func<NpgsqlDataReader, T> read, CancellationToken ct) =>
        Retry.WhenConnectionFailsAsync(async () =>
        {
            await using var command = source.CreateCommand(sql);
            foreach (var value in values) command.Parameters.Add(new NpgsqlParameter { Value = value ?? DBNull.Value });

            await using var row = await command.ExecuteReaderAsync(ct);
            var rows = new List<T>();
            while (await row.ReadAsync(ct)) rows.Add(read(row));
            return rows;
        }, ct);
}
