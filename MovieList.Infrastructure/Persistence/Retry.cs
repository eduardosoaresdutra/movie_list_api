using Npgsql;

namespace MovieList.Infrastructure.Persistence;

public static class Retry
{
    private static readonly int[] WaitMilliseconds = [100, 500, 2000];

    // Neon suspends an idle database and closes its connections, so the first query after a pause may need a retry.
    public static async Task<T> WhenConnectionFailsAsync<T>(Func<Task<T>> run, CancellationToken ct)
    {
        foreach (var wait in WaitMilliseconds)
        {
            try
            {
                return await run();
            }
            catch (NpgsqlException e) when (e.IsTransient || e.SqlState == PostgresErrorCodes.AdminShutdown)
            {
                await Task.Delay(wait, ct);
            }
        }

        return await run();
    }
}
