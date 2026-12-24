using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.Application.Groups;

public sealed class GroupService(IGroupRepository groups, IUserRepository users) : IGroupService
{
    // Someone outside a group gets the same answer whether or not the group exists.
    public static readonly Error GroupNotFound =
        new(ErrorKind.NotFound, "That group does not exist, or you are not in it.");

    private static readonly Error InvitationNotFound = new(ErrorKind.NotFound, "That invitation is no longer open.");

    public async Task<IReadOnlyList<GroupSummary>> ListAsync(int userId, CancellationToken ct) =>
        await groups.ListForMemberAsync(userId, ct);

    public async Task<Result<GroupDetails>> GetAsync(int userId, int groupId, CancellationToken ct)
    {
        var group = await groups.FindForMemberAsync(groupId, userId, ct);
        if (group is null) return GroupNotFound;

        return new GroupDetails(group.Id, group.Name,
            [.. group.Members.Select(m => m.Username).Order(StringComparer.OrdinalIgnoreCase)],
            [.. group.Invitations.Select(i => i.Username).Order(StringComparer.OrdinalIgnoreCase)]);
    }

    public async Task<Result<GroupSummary>> CreateAsync(int userId, string name, CancellationToken ct)
    {
        var creator = await users.FindAsync(userId, ct);
        if (creator is null) return new Error(ErrorKind.Unauthorized, "Sign in again.");

        var group = Group.Create(name.Trim(), creator);
        await groups.AddAsync(group, ct);
        return new GroupSummary(group.Id, group.Name, group.Members.Count);
    }

    public async Task<Result<Done>> InviteAsync(int userId, int groupId, string username, CancellationToken ct)
    {
        var group = await groups.FindForMemberAsync(groupId, userId, ct);
        if (group is null) return GroupNotFound;

        var invitee = await users.FindByUsernameAsync(username.Trim(), ct);
        if (invitee is null) return new Error(ErrorKind.NotFound, "Nobody has that username. Your friend needs an account first.");
        if (group.HasMember(invitee.Id)) return new Error(ErrorKind.Conflict, $"{invitee.Username} is already in this group.");
        if (group.HasInvited(invitee.Id)) return AlreadyInvited(invitee);

        return await groups.TryInviteAsync(group.Invite(invitee, userId), ct) ? new Done() : AlreadyInvited(invitee);
    }

    public async Task<IReadOnlyList<InvitationDetails>> ListInvitationsAsync(int userId, CancellationToken ct) =>
        await groups.ListInvitationsAsync(userId, ct);

    public async Task<Result<Done>> AcceptInvitationAsync(int userId, int groupId, CancellationToken ct) =>
        await groups.TryAcceptInvitationAsync(groupId, userId, ct) ? new Done() : InvitationNotFound;

    public async Task<Result<Done>> DeclineInvitationAsync(int userId, int groupId, CancellationToken ct) =>
        await groups.TryDeclineInvitationAsync(groupId, userId, ct) ? new Done() : InvitationNotFound;

    private static Error AlreadyInvited(User invitee) =>
        new(ErrorKind.Conflict, $"{invitee.Username} already has an invitation to this group.");
}
