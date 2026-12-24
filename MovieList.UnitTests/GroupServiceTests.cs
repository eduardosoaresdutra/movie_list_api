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

    private readonly User _dana = TestUser.Named("Dana", 1);
    private readonly User _lee = TestUser.Named("Lee", 2);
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
        _groups.Setup(g => g.TryInviteAsync(It.IsAny<Invitation>(), default)).ReturnsAsync(true);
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
        var summary = new GroupSummary(5, "Movie night", 1);
        _groups.Setup(g => g.ListForMemberAsync(1, default)).ReturnsAsync([summary]);

        Assert.Equal([summary], await _service.ListAsync(1, default));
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
        Assert.False(_group.HasMember(2));
        _groups.Verify(g => g.TryInviteAsync(new Invitation(5, 2, "Lee", 1), default), Times.Once);
    }

    [Theory]
    [InlineData("nobody", ErrorKind.NotFound)]
    [InlineData("dana", ErrorKind.Conflict)]
    public async Task Invite_is_refused_for_an_unknown_user_or_a_member(string username, ErrorKind expected)
    {
        var result = await _service.InviteAsync(1, 5, username, default);

        Assert.Equal(expected, result.Error?.Kind);
        _groups.Verify(g => g.TryInviteAsync(It.IsAny<Invitation>(), default), Times.Never);
    }

    [Fact]
    public async Task Invite_is_refused_the_second_time()
    {
        await _service.InviteAsync(1, 5, "lee", default);

        Assert.Equal(ErrorKind.Conflict, (await _service.InviteAsync(1, 5, "lee", default)).Error?.Kind);
        Assert.Single(_group.Invitations);
    }

    [Fact]
    public async Task Invite_is_refused_when_someone_else_invites_the_same_friend_first()
    {
        _groups.Setup(g => g.TryInviteAsync(It.IsAny<Invitation>(), default)).ReturnsAsync(false);

        Assert.Equal(ErrorKind.Conflict, (await _service.InviteAsync(1, 5, "lee", default)).Error?.Kind);
    }

    [Fact]
    public async Task Accept_and_decline_answer_the_users_own_invitation()
    {
        _groups.Setup(g => g.TryAcceptInvitationAsync(5, 2, default)).ReturnsAsync(true);
        _groups.Setup(g => g.TryDeclineInvitationAsync(6, 2, default)).ReturnsAsync(true);

        Assert.Null((await _service.AcceptInvitationAsync(2, 5, default)).Error);
        Assert.Null((await _service.DeclineInvitationAsync(2, 6, default)).Error);
    }

    [Fact]
    public async Task Nobody_can_answer_an_invitation_they_do_not_have()
    {
        Assert.Equal(ErrorKind.NotFound, (await _service.AcceptInvitationAsync(2, 5, default)).Error?.Kind);
        Assert.Equal(ErrorKind.NotFound, (await _service.DeclineInvitationAsync(2, 5, default)).Error?.Kind);
    }

    [Fact]
    public async Task Invitations_name_the_group_and_who_sent_them()
    {
        var invitation = new InvitationDetails(5, "Movie night", "Dana");
        _groups.Setup(g => g.ListInvitationsAsync(2, default)).ReturnsAsync([invitation]);

        Assert.Equal([invitation], await _service.ListInvitationsAsync(2, default));
    }
}
