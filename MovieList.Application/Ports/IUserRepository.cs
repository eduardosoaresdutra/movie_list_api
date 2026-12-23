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

    /// <summary>Saves changes to a user that this repository returned.</summary>
    Task SaveAsync(User user, CancellationToken ct);
}
