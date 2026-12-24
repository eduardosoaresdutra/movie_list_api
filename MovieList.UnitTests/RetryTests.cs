using MovieList.Infrastructure.Persistence;
using Npgsql;

namespace MovieList.UnitTests;

public class RetryTests
{
    private int _attempts;

    [Fact]
    public async Task Tries_again_when_the_connection_was_lost()
    {
        var result = await Retry.WhenConnectionFailsAsync(() => FailOnceWith(new NpgsqlException("lost", new IOException())), default);

        Assert.Equal(("done", 2), (result, _attempts));
    }

    [Fact]
    public async Task Tries_again_when_the_database_shut_down()
    {
        var result = await Retry.WhenConnectionFailsAsync(() => FailOnceWith(Refusal(PostgresErrorCodes.AdminShutdown)), default);

        Assert.Equal(("done", 2), (result, _attempts));
    }

    [Fact]
    public async Task Does_not_repeat_a_statement_that_the_database_refused()
    {
        await Assert.ThrowsAsync<PostgresException>(() =>
            Retry.WhenConnectionFailsAsync(() => FailOnceWith(Refusal(PostgresErrorCodes.UniqueViolation)), default));

        Assert.Equal(1, _attempts);
    }

    private Task<string> FailOnceWith(Exception error) =>
        ++_attempts == 1 ? Task.FromException<string>(error) : Task.FromResult("done");

    private static PostgresException Refusal(string code) => new("refused", "ERROR", "ERROR", code);
}
