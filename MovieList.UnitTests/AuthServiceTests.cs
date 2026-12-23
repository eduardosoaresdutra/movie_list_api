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
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        _auth = new AuthService(_users.Object, _hasher.Object, _tokens.Object);
        _tokens.Setup(t => t.Issue(It.IsAny<User>())).Returns("token");
    }

    [Fact]
    public async Task Register_saves_the_hash_and_not_the_password()
    {
        User? saved = null;
        _hasher.Setup(h => h.Hash("correct horse")).Returns("hashed");
        _users.Setup(u => u.TryAddAsync(It.IsAny<User>(), default))
            .Callback<User, CancellationToken>((user, _) => saved = user)
            .ReturnsAsync(true);

        var result = await _auth.RegisterAsync("Dana", "correct horse", default);

        Assert.Equal(new SignedIn("Dana", "token"), result.Value);
        Assert.Equal("hashed", saved!.PasswordHash);
        Assert.Equal("DANA", saved.NormalizedUsername);
    }

    [Fact]
    public async Task Register_refuses_a_taken_username()
    {
        _users.Setup(u => u.TryAddAsync(It.IsAny<User>(), default)).ReturnsAsync(false);

        var result = await _auth.RegisterAsync("Dana", "correct horse", default);

        Assert.Equal(ErrorKind.Conflict, result.Error?.Kind);
        _tokens.Verify(t => t.Issue(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_returns_a_token_for_the_right_password()
    {
        GivenUser();
        _hasher.Setup(h => h.Verify("hashed", "correct horse")).Returns(true);

        var result = await _auth.LoginAsync("dana", "correct horse", default);

        Assert.Equal(new SignedIn("Dana", "token"), result.Value);
    }

    [Fact]
    public async Task Login_gives_the_same_answer_for_a_wrong_password_and_an_unknown_user()
    {
        GivenUser();

        var wrongPassword = await _auth.LoginAsync("dana", "wrong", default);
        var unknownUser = await _auth.LoginAsync("nobody", "wrong", default);

        Assert.Equal(ErrorKind.Unauthorized, wrongPassword.Error?.Kind);
        Assert.Equal(wrongPassword.Error, unknownUser.Error);
    }

    private void GivenUser() =>
        _users.Setup(u => u.FindByUsernameAsync("dana", default)).ReturnsAsync(
            new User { Id = 1, Username = "Dana", NormalizedUsername = "DANA", PasswordHash = "hashed" });
}
