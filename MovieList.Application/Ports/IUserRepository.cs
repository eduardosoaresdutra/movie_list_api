using MovieList.Domain;

namespace MovieList.Application.Ports;

public enum AddUserResult { Added, UsernameTaken, EmailTaken }

public interface IUserRepository
{
    Task<User?> FindAsync(int id, CancellationToken ct);
    Task<User?> FindByUsernameAsync(string username, CancellationToken ct);
    Task<User?> FindByEmailAsync(string email, CancellationToken ct);

    /// <summary>Saves a new user, unless someone else has the username or the email.</summary>
    Task<AddUserResult> TryAddAsync(User user, CancellationToken ct);

    /// <summary>Saves a user's failed sign-ins and lock, and nothing else about the user.</summary>
    Task SaveLockoutAsync(User user, CancellationToken ct);
}
