using MovieList.Application.Groups;
using MovieList.Domain;

namespace MovieList.Application.Ports;

public interface IGroupRepository
{
    /// <summary>The groups a user is in, by name.</summary>
    Task<List<GroupSummary>> ListForMemberAsync(int userId, CancellationToken ct);

    Task<bool> IsMemberAsync(int groupId, int userId, CancellationToken ct);

    /// <summary>The group with its members and invitations, or null when the user is not a member.</summary>
    Task<Group?> FindForMemberAsync(int groupId, int userId, CancellationToken ct);

    /// <summary>A user's open invitations, newest first.</summary>
    Task<List<InvitationDetails>> ListInvitationsAsync(int userId, CancellationToken ct);

    /// <summary>Saves a new group with its first member, and sets its id.</summary>
    Task AddAsync(Group group, CancellationToken ct);

    /// <summary>Returns false when the user already has an invitation to the group.</summary>
    Task<bool> TryInviteAsync(Invitation invitation, CancellationToken ct);

    /// <summary>Turns an invitation into a membership. Returns false when there is no such invitation.</summary>
    Task<bool> TryAcceptInvitationAsync(int groupId, int userId, CancellationToken ct);

    /// <summary>Returns false when there is no such invitation.</summary>
    Task<bool> TryDeclineInvitationAsync(int groupId, int userId, CancellationToken ct);
}
