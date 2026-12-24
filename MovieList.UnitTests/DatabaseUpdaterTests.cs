using System.Text.RegularExpressions;
using MovieList.Infrastructure.Persistence;

namespace MovieList.UnitTests;

public partial class DatabaseUpdaterTests
{
    [Fact]
    public void Changes_are_built_in_and_start_with_the_tables()
    {
        Assert.Equal("0001_tables.sql", DatabaseUpdater.Changes[0].Name);
        Assert.All(DatabaseUpdater.Changes, change => Assert.Matches(@"^\d{4}_\w+\.sql$", change.Name));
    }

    // Procedures run again on every update, so each one has to replace itself.
    [Fact]
    public void Procedures_are_built_in_and_can_run_again()
    {
        Assert.NotEmpty(DatabaseUpdater.Procedures);
        Assert.All(DatabaseUpdater.Procedures, file =>
            Assert.Equal(AnyCreate().Count(file.Sql), CreateOrReplace().Count(file.Sql)));
    }

    [GeneratedRegex(@"^CREATE\b", RegexOptions.Multiline)]
    private static partial Regex AnyCreate();

    [GeneratedRegex(@"^CREATE OR REPLACE PROCEDURE\b", RegexOptions.Multiline)]
    private static partial Regex CreateOrReplace();
}
