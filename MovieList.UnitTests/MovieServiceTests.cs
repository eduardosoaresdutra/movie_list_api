using MovieList.Application;
using MovieList.Application.Movies;
using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.UnitTests;

public class MovieServiceTests
{
    private readonly Mock<IMovieRepository> _movies = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly MovieService _service;

    public MovieServiceTests() => _service = new MovieService(_movies.Object, _users.Object);

    [Fact]
    public async Task Add_trims_the_title_and_records_who_added_it()
    {
        var dana = new User { Id = 1, Username = "Dana", NormalizedUsername = "DANA" };
        _users.Setup(u => u.FindAsync(1, default)).ReturnsAsync(dana);

        var result = await _service.AddAsync(1, "  Alien ", default);

        Assert.Equal("Alien", result.Value.Title);
        Assert.Equal("Dana", result.Value.AddedBy);
        _movies.Verify(m => m.AddAsync(It.Is<Movie>(movie => movie.AddedBy == dana), default));
    }

    [Fact]
    public async Task Add_is_refused_when_the_account_no_longer_exists()
    {
        var result = await _service.AddAsync(1, "Alien", default);

        Assert.Equal(ErrorKind.Unauthorized, result.Error?.Kind);
        _movies.Verify(m => m.AddAsync(It.IsAny<Movie>(), default), Times.Never);
    }

    [Fact]
    public async Task Changing_a_missing_movie_reports_not_found()
    {
        Assert.Equal(ErrorKind.NotFound, (await _service.SetWatchedAsync(9, true, default)).Error?.Kind);
        Assert.Equal(ErrorKind.NotFound, (await _service.RemoveAsync(9, default)).Error?.Kind);
    }
}
