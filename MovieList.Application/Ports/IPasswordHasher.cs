namespace MovieList.Application.Ports;

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>
    /// Checks a password. With no hash, because the user does not exist, it returns false but takes
    /// as long as a real check, so the response time does not give away which usernames exist.
    /// </summary>
    bool Verify(string? hash, string password);
}
