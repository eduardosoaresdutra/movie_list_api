using MovieList.Application;
using MovieList.Application.Groups;
using MovieList.Application.Ports;
using MovieList.Domain;

namespace MovieList.UnitTests;

public class GroupServiceTests
{
    private readonly Mock<IGroupRepository> _groups = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly GroupService _service;

    private readonly User _dana = NewUser(1, "Dana");
    private readonly User _lee = NewUser(2, "Lee");
    private readonly Group _group;

    public GroupServiceTests()
    {
        _service = new GroupService(_groups.Object, _users.Object);
        _group = Group.Create("Movie night", _dana);
        _group.Id = 5;

        _users.Setup(u => u.FindAsync(1, default)).ReturnsAsync(_dana);
        _users.Setup(u => u.FindByUsernameAsync("lee", default)).ReturnsAsync(_lee);
        _users.Setup(u => u.FindByUsernameAsync("dana", default)).ReturnsAsync(_dana);
        _groups.Setup(g => g.FindForMemberAsync(5, 1, default)).ReturnsAsync(_group);
        _groups.Setup(g => g.TrySaveAsync(_group, default)).ReturnsAsync(true);
    }

    [Fact]
    public async Task Create_makes_the_creator_the_first_member()
    {
        Group? saved = null;
        _groups.Setup(g => g.AddAsync(It.IsAny<Group>(), default)).Callback<Group, CancellationToken>((g, _) => saved = g);

        var result = await _service.CreateAsync(1, "  Horror fans ", default);

        Assert.Equal("Horror fans", result.Value.Name);
        Assert.Equal(1, result.Value.MemberCount);
        Assert.True(saved!.HasMember(1));
    }

    [Fact]
    public async Task List_returns_the_groups_the_user_is_in()
    {
        _groups.Setup(g => g.ListForMemberAsync(1, default)).ReturnsAsync([_group]);

        Assert.Equal([new GroupSummary(5, "Movie night", 1)], await _service.ListAsync(1, default));
    }

    [Fact]
    public async Task Get_shows_members_and_open_invitations()
    {
        _group.Invite(_lee, invitedById: 1);

        var details = (await _service.GetAsync(1, 5, default)).Value;

        Assert.Equal(["Dana"], details.Members);
        Assert.Equal(["Lee"], details.Invited);
    }

    [Fact]
    public async Task Someone_outside_the_group_can_neither_see_it_nor_invite_to_it()
    {
        Assert.Equal(GroupService.GroupNotFound, (await _service.GetAsync(2, 5, default)).Error);
        Assert.Equal(GroupService.GroupNotFound, (await _service.InviteAsync(2, 5, "lee", default)).Error);
        Assert.Empty(_group.Invitations);
    }

    [Fact]
    public async Task Invite_saves_an_invitation_but_does_not_add_a_member()
    {
        var result = await _service.InviteAsync(1, 5, " lee ", default);

        Assert.Null(result.Error);
        Assert.True(_group.HasInvited(2));
        Assert.False(_group.HasMember(2));
        _groups.Verify(g => g.TrySaveAsync(_group, default));
    }

    [Theory]
    [InlineData("nobody", ErrorKind.NotFound)]
    [InlineData("dana", ErrorKind.Conflict)]
    public async Task Invite_is_refused_for_an_unknown_user_or_a_member(string username, ErrorKind expected)
    {
        var result = await _service.InviteAsync(1, 5, username, default);

        Assert.Equal(expected, result.Error?.Kind);
        _groups.Verify(g => g.TrySaveAsync(It.IsAny<Group>(), default), Times.Never);
    }

    [Fact]
    public async Task Invite_is_refused_the_second_time()
    {
        await _service.InviteAsync(1, 5, "lee", default);

        Assert.Equal(ErrorKind.Conflict, (await _service.InviteAsync(1, 5, "lee", default)).Error?.Kind);
        Assert.Single(_group.Invitations);
    }

    [Fact]
    public async Task Accept_turns_the_invitation_into_a_membership()
    {
        GivenLeeIsInvited();

        Assert.Null((await _service.AcceptInvitationAsync(2, 5, default)).Error);

        Assert.True(_group.HasMember(2));
        Assert.Empty(_group.Invitations);
    }

    [Fact]
    public async Task Decline_removes_the_invitation_without_joining()
    {
        GivenLeeIsInvited();

        Assert.Null((await _service.DeclineInvitationAsync(2, 5, default)).Error);

        Assert.False(_group.HasMember(2));
        Assert.Empty(_group.Invitations);
    }

    [Fact]
    public async Task Nobody_can_join_without_an_invitation()
    {
        Assert.Equal(ErrorKind.NotFound, (await _service.AcceptInvitationAsync(2, 5, default)).Error?.Kind);
        Assert.False(_group.HasMember(2));
    }

    [Fact]
    public async Task Invitations_name_the_group_and_who_sent_them()
    {
        _groups.Setup(g => g.ListInvitationsAsync(2, default)).ReturnsAsync(
            [new Invitation { GroupId = 5, Group = _group, InvitedBy = _dana }]);

        Assert.Equal([new InvitationDetails(5, "Movie night", "Dana")], await _service.ListInvitationsAsync(2, default));
    }

    private void GivenLeeIsInvited()
    {
        _group.Invite(_lee, invitedById: 1);
        _groups.Setup(g => g.FindForInviteeAsync(5, 2, default)).ReturnsAsync(_group);
    }

    private static User NewUser(int id, string name) =>
        new() { Id = id, Username = name, NormalizedUsername = User.Normalize(name) };
}
