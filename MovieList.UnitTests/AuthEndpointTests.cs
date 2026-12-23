using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MovieList.Api;
using MovieList.Application.Auth;

namespace MovieList.UnitTests;

public sealed class AuthEndpointTests : IDisposable
{
    private readonly ApiFactory _api = new();

    [Fact]
    public async Task Login_puts_the_token_in_a_cookie_that_scripts_and_other_sites_cannot_use()
    {
        _api.Auth.Setup(a => a.LoginAsync("dana@example.com", "correct horse", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SignedIn("Dana", "token"));

        var response = await _api.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest("dana@example.com", "correct horse"));

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("movie_list_session=token;", cookie);
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);
    }

    [Fact]
    public async Task Register_passes_on_the_email_and_username()
    {
        _api.Auth.Setup(a => a.RegisterAsync("dana@example.com", "Dana", "correct horse", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SignedIn("Dana", "token"));

        var response = await Register("dana@example.com");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("movie_list_session=token;", Assert.Single(response.Headers.GetValues("Set-Cookie")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("dana")]
    [InlineData("dana@example")]
    [InlineData("@example.com")]
    [InlineData("dana@example..com")]
    [InlineData("dana smith@example.com")]
    [InlineData("dana@lee@example.com")]
    public async Task Register_refuses_something_that_is_not_an_email(string? email)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Register(email)).StatusCode);
        _api.Auth.VerifyNoOtherCalls();
    }

    private Task<HttpResponseMessage> Register(string? email) => _api.CreateClient().PostAsJsonAsync(
        "/api/auth/register", new { email, username = "Dana", password = "correct horse" });

    [Theory]
    [InlineData("Cookie")]
    [InlineData("Authorization")]
    public async Task The_session_works_from_the_cookie_or_a_bearer_token(string header)
    {
        _api.Auth.Setup(a => a.GetCurrentUserAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(new CurrentUser("Dana"));
        var token = ApiFactory.TokenFor(7);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        if (header == "Cookie") request.Headers.Add("Cookie", $"{SessionCookie.Name}={token}");
        else request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _api.CreateClient().SendAsync(request);

        Assert.Equal(new CurrentUser("Dana"), await response.Content.ReadFromJsonAsync<CurrentUser>());
    }

    [Fact]
    public async Task A_missing_or_forged_token_is_refused()
    {
        var client = _api.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiFactory.TokenFor(7) + "x");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Too_many_logins_in_a_minute_are_refused()
    {
        _api.Auth.Setup(a => a.LoginAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SignedIn("Dana", "token"));
        var client = _api.CreateClient();

        for (var i = 0; i < AuthRateLimit.PerMinute; i++)
            Assert.Equal(HttpStatusCode.OK, (await Login()).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Login()).StatusCode);

        Task<HttpResponseMessage> Login() => client.PostAsJsonAsync("/api/auth/login", new LoginRequest("dana@example.com", "guess"));
    }

    public void Dispose() => _api.Dispose();
}
