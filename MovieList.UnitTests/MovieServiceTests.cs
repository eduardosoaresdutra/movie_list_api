using MovieList.Application;
using MovieList.Application.Groups;
using MovieList.Application.Movies;
using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.UnitTests;

public class MovieServiceTests
{
    private const int Dana = 1, Lee = 2, Outsider = 9, GroupId = 5;
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly Mock<IMovieRepository> _movies = new();
    private readonly Mock<IGroupRepository> _groups = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly User _dana = new() { Id = Dana, Username = "Dana", NormalizedUsername = "DANA" };
    private readonly MovieService _service;

    public MovieServiceTests()
    {
        _service = new MovieService(_movies.Object, _groups.Object, _users.Object);
        _groups.Setup(g => g.IsMemberAsync(GroupId, It.IsIn(Dana, Lee), default)).ReturnsAsync(true);
        _users.Setup(u => u.FindAsync(Dana, default)).ReturnsAsync(_dana);
    }

    [Fact]
    public async Task Add_saves_every_field()
    {
        Movie? saved = null;
        _movies.Setup(m => m.AddAsync(It.IsAny<Movie>(), default)).Callback<Movie, CancellationToken>((m, _) => saved = m);

        var result = await _service.AddAsync(Dana, GroupId, new NewMovie(" Alien ", " In space ", Genre.Horror, Png), default);

        Assert.Equal(("Alien", "In space", Genre.Horror, true, "Dana"),
            (result.Value.Title, result.Value.Description, result.Value.Genre, result.Value.HasImage, result.Value.AddedBy));
        Assert.Equal((GroupId, "image/png", Png), (saved!.GroupId, saved.ImageType, saved.Image!.Content));
    }

    [Fact]
    public async Task Add_works_without_a_description_or_an_image()
    {
        var movie = (await _service.AddAsync(Dana, GroupId, new NewMovie("Alien", "  ", Genre.Horror, null), default)).Value;

        Assert.Null(movie.Description);
        Assert.False(movie.HasImage);
        Assert.Equal((null, 0, null), (movie.AverageVote, movie.VoteCount, movie.MyVote));
    }

    [Fact]
    public async Task Add_refuses_files_that_are_too_big_or_not_images()
    {
        var tooBig = new byte[ImageFile.MaxBytes + 1];
        Png.CopyTo(tooBig, 0);

        foreach (var image in new[] { tooBig, "not an image"u8.ToArray() })
        {
            var result = await _service.AddAsync(Dana, GroupId, new NewMovie("Alien", null, Genre.Horror, image), default);
            Assert.Equal(ErrorKind.Invalid, result.Error?.Kind);
        }

        _movies.Verify(m => m.AddAsync(It.IsAny<Movie>(), default), Times.Never);
    }

    [Fact]
    public async Task List_is_ordered_by_votes_and_shows_the_users_own_vote()
    {
        _movies.Setup(m => m.ListAsync(GroupId, default)).ReturnsAsync(
        [
            NewMovie("Second", (Dana, 1), (Lee, 2)),
            NewMovie("First", (Lee, 5)),
        ]);

        var list = (await _service.ListAsync(Dana, GroupId, default)).Value;

        Assert.Equal(["First", "Second"], list.Select(m => m.Title));
        Assert.Equal([null, 1], list.Select(m => m.MyVote));
        Assert.Equal([5.0, 1.5], list.Select(m => m.AverageVote));
    }

    [Fact]
    public async Task Vote_is_saved_for_the_signed_in_user()
    {
        _movies.Setup(m => m.SetVoteAsync(GroupId, 3, Dana, 0, default)).ReturnsAsync(true);

        Assert.Null((await _service.VoteAsync(Dana, GroupId, 3, 0, default)).Error);
    }

    [Fact]
    public async Task Vote_outside_0_to_5_is_refused()
    {
        Assert.Equal(ErrorKind.Invalid, (await _service.VoteAsync(Dana, GroupId, 3, 6, default)).Error?.Kind);
        _movies.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Changing_a_missing_movie_reports_not_found()
    {
        Assert.Equal(ErrorKind.NotFound, (await _service.VoteAsync(Dana, GroupId, 3, 5, default)).Error?.Kind);
        Assert.Equal(ErrorKind.NotFound, (await _service.SetWatchedAsync(Dana, GroupId, 3, true, default)).Error?.Kind);
        Assert.Equal(ErrorKind.NotFound, (await _service.RemoveAsync(Dana, GroupId, 3, default)).Error?.Kind);
        Assert.Equal(ErrorKind.NotFound, (await _service.GetImageAsync(Dana, GroupId, 3, default)).Error?.Kind);
    }

    [Fact]
    public async Task Someone_outside_the_group_can_do_nothing()
    {
        Error?[] errors =
        [
            (await _service.ListAsync(Outsider, GroupId, default)).Error,
            (await _service.GetImageAsync(Outsider, GroupId, 3, default)).Error,
            (await _service.AddAsync(Outsider, GroupId, new NewMovie("Alien", null, Genre.Horror, null), default)).Error,
            (await _service.VoteAsync(Outsider, GroupId, 3, 5, default)).Error,
            (await _service.SetWatchedAsync(Outsider, GroupId, 3, true, default)).Error,
            (await _service.RemoveAsync(Outsider, GroupId, 3, default)).Error,
        ];

        Assert.All(errors, error => Assert.Equal(GroupService.GroupNotFound, error));
        _movies.VerifyNoOtherCalls();
    }

    private Movie NewMovie(string title, params (int UserId, int Score)[] votes)
    {
        var movie = new Movie { Title = title, AddedBy = _dana };
        movie.Votes.AddRange(votes.Select(v => new Vote { UserId = v.UserId, Score = v.Score }));
        return movie;
    }
}
