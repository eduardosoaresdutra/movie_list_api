using MovieList.Infrastructure.Persistence;

namespace MovieList.UnitTests;

public sealed class NeonConnectionTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("movie-list-");
    private readonly string _api;

    public NeonConnectionTests() => _api = _root.CreateSubdirectory("MovieList.Api").FullName;

    [Theory]
    [InlineData(null, ".env.local")]
    [InlineData("", ".env.local")]
    [InlineData(".env.local", ".env.local")]
    [InlineData(".env.dev.local", ".env.dev.local")]
    public void Finds_the_chosen_file_in_a_folder_above(string? chosen, string expected)
    {
        Create(".env.local");
        Create(".env.dev.local");

        Assert.Equal([Path.Combine(_root.FullName, expected)], NeonConnection.FindEnvFiles(_api, chosen));
    }

    [Fact]
    public void Never_uses_another_file_when_the_chosen_one_is_missing()
    {
        Create(".env.local");

        var error = Assert.Throws<FileNotFoundException>(() => NeonConnection.FindEnvFiles(_api, ".env.dev.local"));
        Assert.Contains(".env.dev.local", error.Message);
    }

    public void Dispose() => _root.Delete(recursive: true);

    private void Create(string name) => File.WriteAllText(Path.Combine(_root.FullName, name), "");
}
