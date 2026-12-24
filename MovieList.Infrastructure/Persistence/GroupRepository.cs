using MovieList.Application.Groups;
using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.Infrastructure.Persistence;

public sealed class GroupRepository(Database db) : IGroupRepository
{
    public Task<List<GroupSummary>> ListForMemberAsync(int userId, CancellationToken ct) =>
        db.ListAsync("""
            SELECT g.id, g.name, (SELECT count(*)::integer FROM group_members WHERE group_id = g.id)
            FROM groups g
            JOIN group_members me ON me.group_id = g.id AND me.user_id = $1
            ORDER BY g.name, g.id
            """, [userId], row => new GroupSummary(row.GetInt32(0), row.GetString(1), row.GetInt32(2)), ct);

    public Task<bool> IsMemberAsync(int groupId, int userId, CancellationToken ct) =>
        db.SingleAsync("SELECT EXISTS (SELECT 1 FROM group_members WHERE group_id = $1 AND user_id = $2)",
            [groupId, userId], row => row.GetBoolean(0), ct);

    public async Task<Group?> FindForMemberAsync(int groupId, int userId, CancellationToken ct)
    {
        // One row for each person in the group or invited to it. Only the invited have an invited_by_id.
        var people = await db.ListAsync("""
            SELECT g.name, u.id, u.username, person.invited_by_id
            FROM groups g
            JOIN (
                SELECT group_id, user_id, NULL::integer AS invited_by_id FROM group_members
                UNION ALL
                SELECT group_id, user_id, invited_by_id FROM invitations
            ) person ON person.group_id = g.id
            JOIN users u ON u.id = person.user_id
            WHERE g.id = $1 AND EXISTS (SELECT 1 FROM group_members WHERE group_id = g.id AND user_id = $2)
            """, [groupId, userId], row => new
        {
            GroupName = row.GetString(0),
            UserId = row.GetInt32(1),
            Username = row.GetString(2),
            InvitedById = row.IsDBNull(3) ? (int?)null : row.GetInt32(3),
        }, ct);
        if (people.Count == 0) return null;

        var group = new Group { Id = groupId, Name = people[0].GroupName };
        foreach (var person in people)
        {
            if (person.InvitedById is { } invitedById)
                group.Invitations.Add(new Invitation(groupId, person.UserId, person.Username, invitedById));
            else
                group.Members.Add(new Membership(person.UserId, person.Username));
        }
        return group;
    }

    public Task<List<InvitationDetails>> ListInvitationsAsync(int userId, CancellationToken ct) =>
        db.ListAsync("""
            SELECT g.id, g.name, sender.username
            FROM invitations i
            JOIN groups g ON g.id = i.group_id
            JOIN users sender ON sender.id = i.invited_by_id
            WHERE i.user_id = $1
            ORDER BY i.created_at DESC
            """, [userId], row => new InvitationDetails(row.GetInt32(0), row.GetString(1), row.GetString(2)), ct);

    public async Task AddAsync(Group group, CancellationToken ct) =>
        group.Id = await db.SingleAsync("CALL create_group($1, $2, NULL)",
            [group.Name, group.Members.Single().UserId], row => row.GetInt32(0), ct);

    public Task<bool> TryInviteAsync(Invitation invitation, CancellationToken ct) =>
        db.SingleAsync("CALL invite_to_group($1, $2, $3, NULL)",
            [invitation.GroupId, invitation.UserId, invitation.InvitedById], row => row.GetBoolean(0), ct);

    public Task<bool> TryAcceptInvitationAsync(int groupId, int userId, CancellationToken ct) =>
        db.SingleAsync("CALL accept_invitation($1, $2, NULL)", [groupId, userId], row => row.GetBoolean(0), ct);

    public Task<bool> TryDeclineInvitationAsync(int groupId, int userId, CancellationToken ct) =>
        db.SingleAsync("CALL decline_invitation($1, $2, NULL)", [groupId, userId], row => row.GetBoolean(0), ct);
}
