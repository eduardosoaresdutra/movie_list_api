namespace MovieList.Domain;

// Friends who share a movie list. Only members see what is inside.
public class Group
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<Membership> Members { get; } = [];
    public List<Invitation> Invitations { get; } = [];

    // Whoever creates a group is its first member.
    public static Group Create(string name, User creator) =>
        new() { Name = name, Members = { new Membership { UserId = creator.Id, User = creator } } };

    public bool HasMember(int userId) => Members.Any(m => m.UserId == userId);

    public bool HasInvited(int userId) => Invitations.Any(i => i.UserId == userId);

    public void Invite(User invitee, int invitedById)
    {
        if (!HasMember(invitedById)) throw new InvalidOperationException("Only members can invite.");
        if (HasMember(invitee.Id) || HasInvited(invitee.Id)) throw new InvalidOperationException("Already in or invited.");
        Invitations.Add(new Invitation { UserId = invitee.Id, User = invitee, InvitedById = invitedById });
    }

    public void Accept(int userId)
    {
        Decline(userId);
        Members.Add(new Membership { UserId = userId });
    }

    public void Decline(int userId) => Invitations.Remove(Invitations.Single(i => i.UserId == userId));
}

public class Membership
{
    public int GroupId { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTimeOffset JoinedAt { get; set; }
}

// An invitation that waits for an answer. Accepting or declining removes it.
public class Invitation
{
    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int InvitedById { get; set; }
    public User InvitedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
}
