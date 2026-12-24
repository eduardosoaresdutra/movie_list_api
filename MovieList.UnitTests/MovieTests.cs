using MovieList.Domain;

namespace MovieList.UnitTests;

public class MovieTests
{
    [Fact]
    public void Movies_are_ordered_from_most_to_least_wanted()
    {
        var movies = new[]
        {
            NewMovie("No votes yet"),
            NewMovie("Watched favourite", 5, 5).AsWatched(),
            NewMovie("Nobody wants it", 0, 0),
            NewMovie("Average 4 with one vote", 4),
            NewMovie("Average 4 with two votes", 3, 5),
            NewMovie("Everybody wants it", 5, 5),
        };

        Assert.Equal(
            ["Everybody wants it", "Average 4 with two votes", "Average 4 with one vote", "Nobody wants it", "No votes yet", "Watched favourite"],
            Movie.MostWantedFirst(movies).Select(m => m.Title));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void Votes_go_from_0_to_5(int score, bool valid) => Assert.Equal(valid, Movie.IsValidVote(score));

    [Theory]
    [InlineData("image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 })]
    [InlineData("image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })]
    [InlineData("image/gif", new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 })]
    [InlineData("image/webp", new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4, 0x57, 0x45, 0x42, 0x50 })]
    public void Images_are_recognised_by_their_content(string type, byte[] content) =>
        Assert.Equal(type, ImageFile.FromBytes(content)?.ContentType);

    [Fact]
    public void Other_files_are_not_images()
    {
        Assert.Null(ImageFile.FromBytes("<svg onload=alert(1)>"u8.ToArray()));
        Assert.Null(ImageFile.FromBytes([]));
    }

    private static Movie NewMovie(string title, params int[] votes)
    {
        var movie = new Movie { Title = title, AddedBy = "Dana" };
        movie.Votes.AddRange(votes.Select((score, i) => new Vote { UserId = i + 1, Score = score }));
        return movie;
    }
}

file static class MovieTestExtensions
{
    public static Movie AsWatched(this Movie movie)
    {
        movie.Watched = true;
        return movie;
    }
}
