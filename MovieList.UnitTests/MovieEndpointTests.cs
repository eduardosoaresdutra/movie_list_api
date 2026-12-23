using System.Net;
using System.Net.Http.Headers;
using MovieList.Application;
using MovieList.Application.Movies;
using MovieList.Domain;

namespace MovieList.UnitTests;

public sealed class MovieEndpointTests : IDisposable
{
    private readonly ApiFactory _api = new();
    private readonly HttpClient _client;

    public MovieEndpointTests()
    {
        _client = _api.CreateClient();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFactory.TokenFor(1));
    }

    [Fact]
    public async Task Add_reads_the_form_and_its_image()
    {
        NewMovie? received = null;
        _api.Movies.Setup(m => m.AddAsync(1, 5, It.IsAny<NewMovie>(), It.IsAny<CancellationToken>()))
            .Callback<int, int, NewMovie, CancellationToken>((_, _, movie, _) => received = movie)
            .ReturnsAsync(new MovieDetails(3, "Alien", null, Genre.SciFi, true, false, "Dana", default, null, 0, null));

        var response = await _client.PostAsync("/api/groups/5/movies", new MultipartFormDataContent
        {
            { new StringContent("Alien"), "title" },
            { new StringContent("SciFi"), "genre" },
            { new ByteArrayContent([1, 2, 3]), "image", "alien.png" },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("\"genre\":\"SciFi\"", await response.Content.ReadAsStringAsync());
        Assert.Equal(("Alien", null, Genre.SciFi), (received!.Title, received.Description, received.Genre));
        Assert.Equal([1, 2, 3], received.Image!);
    }

    [Theory]
    [InlineData("", "Horror")]
    [InlineData("Alien", "")]
    [InlineData("Alien", "Cooking")]
    [InlineData("Alien", "99")]
    public async Task Add_needs_a_name_and_a_known_genre(string title, string genre)
    {
        var response = await _client.PostAsync("/api/groups/5/movies", new MultipartFormDataContent
        {
            { new StringContent(title), "title" },
            { new StringContent(genre), "genre" },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _api.Movies.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Images_are_served_only_as_the_type_they_are()
    {
        _api.Movies.Setup(m => m.GetImageAsync(1, 5, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImageFile("image/png", [1, 2, 3]));

        var response = await _client.GetAsync("/api/groups/5/movies/3/image");

        Assert.Equal("image/png", response.Content.Headers.ContentType?.ToString());
        Assert.Equal(["nosniff"], response.Headers.GetValues("X-Content-Type-Options"));
        Assert.True(response.Headers.CacheControl?.Private);
    }

    [Fact]
    public async Task Movies_need_a_signed_in_user() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.CreateClient().GetAsync("/api/groups/5/movies")).StatusCode);

    public void Dispose()
    {
        _client.Dispose();
        _api.Dispose();
    }
}
