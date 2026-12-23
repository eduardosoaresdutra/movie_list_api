using MovieList.Infrastructure.Security;

namespace MovieList.UnitTests;

public class SecurityTests
{
    [Fact]
    public void Password_hash_verifies_only_the_same_password()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hash("correct horse");

        Assert.DoesNotContain("correct horse", hash);
        Assert.True(hasher.Verify(hash, "correct horse"));
        Assert.False(hasher.Verify(hash, "Correct horse"));
        Assert.False(hasher.Verify(null, "correct horse"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("too short")]
    public void Tokens_need_a_long_signing_key(string? key) =>
        Assert.Throws<InvalidOperationException>(() => new JwtTokens(key));
}
