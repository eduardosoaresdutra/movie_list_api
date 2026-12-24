namespace MovieList.Domain;

// Friends who share a movie list. Only members see what is inside.
public class Group
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Membership> Members { get; } = [];
    public List<Invitation> Invitations { get; } = [];

    // Whoever creates a group is its first member.
    public static Group Create(string name, User creator) =>
        new() { Name = name, Members = { new Membership(creator.Id, creator.Username) } };

    public bool HasMember(int userId) => Members.Any(m => m.UserId == userId);

    public bool HasInvited(int userId) => Invitations.Any(i => i.UserId == userId);

    public Invitation Invite(User invitee, int invitedById)
    {
        if (!HasMember(invitedById)) throw new InvalidOperationException("Only members can invite.");
        if (HasMember(invitee.Id) || HasInvited(invitee.Id)) throw new InvalidOperationException("Already in or invited.");
        var invitation = new Invitation(Id, invitee.Id, invitee.Username, invitedById);
        Invitations.Add(invitation);
        return invitation;
    }
}

public sealed record Membership(int UserId, string Username);

// An invitation that waits for an answer. Accepting or declining removes it.
public sealed record Invitation(int GroupId, int UserId, string Username, int InvitedById);
