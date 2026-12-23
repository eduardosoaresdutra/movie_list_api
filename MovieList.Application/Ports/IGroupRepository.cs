using MovieList.Domain;

namespace MovieList.Application.Ports;

public interface IGroupRepository
{
    /// <summary>The groups a user is in, by name.</summary>
    Task<List<Group>> ListForMemberAsync(int userId, CancellationToken ct);

    Task<bool> IsMemberAsync(int groupId, int userId, CancellationToken ct);

    /// <summary>The group with its members and invitations, or null when the user is not a member.</summary>
    Task<Group?> FindForMemberAsync(int groupId, int userId, CancellationToken ct);

    /// <summary>The group with its members and invitations, or null when the user has no invitation to it.</summary>
    Task<Group?> FindForInviteeAsync(int groupId, int userId, CancellationToken ct);

    /// <summary>A user's open invitations, newest first.</summary>
    Task<List<Invitation>> ListInvitationsAsync(int userId, CancellationToken ct);

    Task AddAsync(Group group, CancellationToken ct);

    /// <summary>
    /// Saves changes to a group that this repository returned.
    /// Returns false when someone else made the same change first.
    /// </summary>
    Task<bool> TrySaveAsync(Group group, CancellationToken ct);
}
