using MovieList.Domain;

namespace MovieList.Application.Ports;

public interface IUserRepository
{
    Task<User?> FindAsync(int id, CancellationToken ct);
    Task<User?> FindByUsernameAsync(string username, CancellationToken ct);

    /// <summary>Saves a new user. Returns false when the username is taken.</summary>
    Task<bool> TryAddAsync(User user, CancellationToken ct);

    /// <summary>Saves changes to a user that this repository returned.</summary>
    Task SaveAsync(User user, CancellationToken ct);
}
