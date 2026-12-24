using Microsoft.Extensions.Time.Testing;
using MovieList.Application;
using MovieList.Application.Auth;
using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.UnitTests;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenIssuer> _tokens = new();
    private readonly FakeTimeProvider _clock = new();
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        _auth = new AuthService(_users.Object, _hasher.Object, _tokens.Object, _clock);
        _tokens.Setup(t => t.Issue(It.IsAny<User>())).Returns("token");
    }

    [Fact]
    public async Task Register_saves_the_hash_and_not_the_password()
    {
        User? saved = null;
        _hasher.Setup(h => h.Hash("correct horse")).Returns("hashed");
        _users.Setup(u => u.TryAddAsync(It.IsAny<User>(), default))
            .Callback<User, CancellationToken>((user, _) => saved = user)
            .ReturnsAsync(AddUserResult.Added);

        var result = await _auth.RegisterAsync("Dana@example.com", "Dana", "correct horse", default);

        Assert.Equal(new SignedIn("Dana", "token"), result.Value);
        Assert.Equal("hashed", saved!.PasswordHash);
        Assert.Equal("DANA", saved.NormalizedUsername);
        Assert.Equal("Dana@example.com", saved.Email);
        Assert.Equal("DANA@EXAMPLE.COM", saved.NormalizedEmail);
    }

    [Theory]
    [InlineData(AddUserResult.UsernameTaken, "username")]
    [InlineData(AddUserResult.EmailTaken, "email")]
    public async Task Register_says_which_name_is_taken(AddUserResult taken, string named)
    {
        _users.Setup(u => u.TryAddAsync(It.IsAny<User>(), default)).ReturnsAsync(taken);

        var result = await _auth.RegisterAsync("dana@example.com", "Dana", "correct horse", default);

        Assert.Equal(ErrorKind.Conflict, result.Error?.Kind);
        Assert.Contains(named, result.Error!.Message);
        _tokens.Verify(t => t.Issue(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_returns_a_token_for_the_right_password()
    {
        GivenUser();
        _hasher.Setup(h => h.Verify("hashed", "correct horse")).Returns(true);

        var result = await _auth.LoginAsync("dana@example.com", "correct horse", default);

        Assert.Equal(new SignedIn("Dana", "token"), result.Value);
    }

    [Fact]
    public async Task Login_does_not_accept_a_username()
    {
        GivenUser();
        _hasher.Setup(h => h.Verify("hashed", "correct horse")).Returns(true);

        Assert.Equal(ErrorKind.Unauthorized, (await _auth.LoginAsync("Dana", "correct horse", default)).Error?.Kind);
    }

    [Fact]
    public async Task Login_gives_the_same_answer_for_a_wrong_password_and_an_unknown_user()
    {
        GivenUser();

        var wrongPassword = await _auth.LoginAsync("dana@example.com", "wrong", default);
        var unknownUser = await _auth.LoginAsync("nobody@example.com", "wrong", default);

        Assert.Equal(ErrorKind.Unauthorized, wrongPassword.Error?.Kind);
        Assert.Equal(wrongPassword.Error, unknownUser.Error);
    }

    [Fact]
    public async Task Login_locks_the_account_after_five_wrong_passwords()
    {
        GivenUser();
        _hasher.Setup(h => h.Verify("hashed", "correct horse")).Returns(true);

        for (var i = 0; i < 5; i++)
            Assert.Equal(ErrorKind.Unauthorized, (await _auth.LoginAsync("dana@example.com", "wrong", default)).Error?.Kind);

        // Even the right password is refused while the lock lasts.
        Assert.Equal(ErrorKind.TooManyAttempts, (await _auth.LoginAsync("dana@example.com", "correct horse", default)).Error?.Kind);

        _clock.Advance(TimeSpan.FromMinutes(15));
        Assert.Null((await _auth.LoginAsync("dana@example.com", "correct horse", default)).Error);
    }

    [Fact]
    public async Task Login_forgets_earlier_mistakes_after_the_right_password()
    {
        var dana = GivenUser();
        _hasher.Setup(h => h.Verify("hashed", "correct horse")).Returns(true);

        for (var i = 0; i < 4; i++) await _auth.LoginAsync("dana@example.com", "wrong", default);
        await _auth.LoginAsync("dana@example.com", "correct horse", default);

        Assert.Equal(0, dana.FailedSignIns);
        _users.Verify(u => u.SaveLockoutAsync(dana, default), Times.Exactly(5));
    }

    [Fact]
    public async Task Login_checks_a_password_even_when_the_user_is_unknown()
    {
        await _auth.LoginAsync("nobody@example.com", "guess", default);

        _hasher.Verify(h => h.Verify(null, "guess"), Times.Once);
    }

    [Fact]
    public async Task Current_user_is_refused_when_the_account_no_longer_exists() =>
        Assert.Equal(ErrorKind.Unauthorized, (await _auth.GetCurrentUserAsync(1, default)).Error?.Kind);

    private User GivenUser()
    {
        var dana = TestUser.Named("Dana", 1);
        _users.Setup(u => u.FindByEmailAsync("dana@example.com", default)).ReturnsAsync(dana);
        return dana;
    }
}
