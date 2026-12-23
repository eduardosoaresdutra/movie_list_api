using MovieList.Domain;

namespace MovieList.UnitTests;

public static class TestUser
{
    public static User Named(string name, int id) => new()
    {
        Id = id,
        Username = name,
        NormalizedUsername = User.Normalize(name),
        Email = $"{name}@example.com",
        NormalizedEmail = User.Normalize($"{name}@example.com"),
        PasswordHash = "hashed",
    };
}
