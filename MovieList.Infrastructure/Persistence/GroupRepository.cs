using Microsoft.EntityFrameworkCore;
using MovieList.Application.Ports;
using MovieList.Domain;
using Npgsql;

namespace MovieList.Infrastructure.Persistence;

public sealed class GroupRepository(AppDbContext db) : IGroupRepository
{
    public Task<List<Group>> ListForMemberAsync(int userId, CancellationToken ct) =>
        db.Groups.AsNoTracking().Include(g => g.Members)
            .Where(g => g.Members.Any(m => m.UserId == userId))
            .OrderBy(g => g.Name).ThenBy(g => g.Id)
            .ToListAsync(ct);

    public Task<bool> IsMemberAsync(int groupId, int userId, CancellationToken ct) =>
        db.Set<Membership>().AnyAsync(m => m.GroupId == groupId && m.UserId == userId, ct);

    public Task<Group?> FindForMemberAsync(int groupId, int userId, CancellationToken ct) =>
        WithPeople().SingleOrDefaultAsync(g => g.Id == groupId && g.Members.Any(m => m.UserId == userId), ct);

    public Task<Group?> FindForInviteeAsync(int groupId, int userId, CancellationToken ct) =>
        WithPeople().SingleOrDefaultAsync(g => g.Id == groupId && g.Invitations.Any(i => i.UserId == userId), ct);

    public Task<List<Invitation>> ListInvitationsAsync(int userId, CancellationToken ct) =>
        db.Set<Invitation>().AsNoTracking().Include(i => i.Group).Include(i => i.InvitedBy)
            .Where(i => i.UserId == userId)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(ct);

    public Task AddAsync(Group group, CancellationToken ct)
    {
        db.Groups.Add(group);
        return db.SaveChangesAsync(ct);
    }

    public async Task<bool> TrySaveAsync(Group group, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    private IQueryable<Group> WithPeople() =>
        db.Groups.Include(g => g.Members).ThenInclude(m => m.User)
            .Include(g => g.Invitations).ThenInclude(i => i.User)
            .AsSplitQuery();
}
