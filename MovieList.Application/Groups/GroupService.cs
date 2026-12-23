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
        [.. (await groups.ListForMemberAsync(userId, ct)).Select(ToSummary)];

    public async Task<Result<GroupDetails>> GetAsync(int userId, int groupId, CancellationToken ct)
    {
        var group = await groups.FindForMemberAsync(groupId, userId, ct);
        if (group is null) return GroupNotFound;

        return new GroupDetails(group.Id, group.Name,
            [.. group.Members.Select(m => m.User.Username).Order(StringComparer.OrdinalIgnoreCase)],
            [.. group.Invitations.Select(i => i.User.Username).Order(StringComparer.OrdinalIgnoreCase)]);
    }

    public async Task<Result<GroupSummary>> CreateAsync(int userId, string name, CancellationToken ct)
    {
        var creator = await users.FindAsync(userId, ct);
        if (creator is null) return new Error(ErrorKind.Unauthorized, "Sign in again.");

        var group = Group.Create(name.Trim(), creator);
        await groups.AddAsync(group, ct);
        return ToSummary(group);
    }

    public async Task<Result<Done>> InviteAsync(int userId, int groupId, string username, CancellationToken ct)
    {
        var group = await groups.FindForMemberAsync(groupId, userId, ct);
        if (group is null) return GroupNotFound;

        var invitee = await users.FindByUsernameAsync(username.Trim(), ct);
        if (invitee is null) return new Error(ErrorKind.NotFound, "Nobody has that username. Your friend needs an account first.");
        if (group.HasMember(invitee.Id)) return new Error(ErrorKind.Conflict, $"{invitee.Username} is already in this group.");
        if (group.HasInvited(invitee.Id)) return AlreadyInvited(invitee);

        group.Invite(invitee, userId);
        return await groups.TrySaveAsync(group, ct) ? new Done() : AlreadyInvited(invitee);
    }

    public async Task<IReadOnlyList<InvitationDetails>> ListInvitationsAsync(int userId, CancellationToken ct) =>
        [.. (await groups.ListInvitationsAsync(userId, ct))
            .Select(i => new InvitationDetails(i.GroupId, i.Group.Name, i.InvitedBy.Username))];

    public Task<Result<Done>> AcceptInvitationAsync(int userId, int groupId, CancellationToken ct) =>
        AnswerAsync(userId, groupId, group => group.Accept(userId), ct);

    public Task<Result<Done>> DeclineInvitationAsync(int userId, int groupId, CancellationToken ct) =>
        AnswerAsync(userId, groupId, group => group.Decline(userId), ct);

    private async Task<Result<Done>> AnswerAsync(int userId, int groupId, Action<Group> answer, CancellationToken ct)
    {
        var group = await groups.FindForInviteeAsync(groupId, userId, ct);
        if (group is null) return InvitationNotFound;

        answer(group);
        return await groups.TrySaveAsync(group, ct) ? new Done() : InvitationNotFound;
    }

    private static Error AlreadyInvited(User invitee) =>
        new(ErrorKind.Conflict, $"{invitee.Username} already has an invitation to this group.");

    private static GroupSummary ToSummary(Group group) => new(group.Id, group.Name, group.Members.Count);
}
