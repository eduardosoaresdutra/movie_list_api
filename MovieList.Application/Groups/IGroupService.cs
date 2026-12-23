namespace MovieList.Application.Groups;

public sealed record GroupSummary(int Id, string Name, int MemberCount);

public sealed record GroupDetails(int Id, string Name, IReadOnlyList<string> Members, IReadOnlyList<string> Invited);

public sealed record InvitationDetails(int GroupId, string GroupName, string InvitedBy);

// The first argument is always the signed-in user.
public interface IGroupService
{
    Task<IReadOnlyList<GroupSummary>> ListAsync(int userId, CancellationToken ct);
    Task<Result<GroupDetails>> GetAsync(int userId, int groupId, CancellationToken ct);
    Task<Result<GroupSummary>> CreateAsync(int userId, string name, CancellationToken ct);

    Task<Result<Done>> InviteAsync(int userId, int groupId, string username, CancellationToken ct);
    Task<IReadOnlyList<InvitationDetails>> ListInvitationsAsync(int userId, CancellationToken ct);
    Task<Result<Done>> AcceptInvitationAsync(int userId, int groupId, CancellationToken ct);
    Task<Result<Done>> DeclineInvitationAsync(int userId, int groupId, CancellationToken ct);
}
