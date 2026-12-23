namespace MovieList.Domain;

public class User
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public required string NormalizedUsername { get; set; }
    public string PasswordHash { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }

    // Usernames are unique without regard to upper and lower case.
    public static string Normalize(string username) => username.ToUpperInvariant();
}
