using Microsoft.EntityFrameworkCore;
using MovieList.Domain;

namespace MovieList.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<Movie> Movies => Set<Movie>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>(user =>
        {
            user.ToTable("users");
            user.Property(u => u.Id).HasColumnName("id");
            user.Property(u => u.Username).HasColumnName("username").HasMaxLength(40);
            user.Property(u => u.NormalizedUsername).HasColumnName("normalized_username").HasMaxLength(40);
            user.Property(u => u.PasswordHash).HasColumnName("password_hash");
            user.Property(u => u.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            user.Property(u => u.FailedSignIns).HasColumnName("failed_sign_ins").HasDefaultValue(0);
            user.Property(u => u.LockedUntil).HasColumnName("locked_until");
            user.HasIndex(u => u.NormalizedUsername).IsUnique();
        });

        model.Entity<Group>(group =>
        {
            group.ToTable("groups");
            group.Property(g => g.Id).HasColumnName("id");
            group.Property(g => g.Name).HasColumnName("name").HasMaxLength(60);
            group.Property(g => g.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            group.HasMany(g => g.Members).WithOne().HasForeignKey(m => m.GroupId);
            group.HasMany(g => g.Invitations).WithOne(i => i.Group).HasForeignKey(i => i.GroupId);
        });

        model.Entity<Membership>(member =>
        {
            member.ToTable("group_members");
            member.HasKey(m => new { m.GroupId, m.UserId });
            member.Property(m => m.GroupId).HasColumnName("group_id");
            member.Property(m => m.UserId).HasColumnName("user_id");
            member.Property(m => m.JoinedAt).HasColumnName("joined_at").HasDefaultValueSql("now()");
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
        });

        model.Entity<Invitation>(invitation =>
        {
            invitation.ToTable("invitations");
            invitation.HasKey(i => new { i.GroupId, i.UserId });
            invitation.Property(i => i.GroupId).HasColumnName("group_id");
            invitation.Property(i => i.UserId).HasColumnName("user_id");
            invitation.Property(i => i.InvitedById).HasColumnName("invited_by_id");
            invitation.Property(i => i.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            invitation.HasOne(i => i.User).WithMany().HasForeignKey(i => i.UserId);
            invitation.HasOne(i => i.InvitedBy).WithMany().HasForeignKey(i => i.InvitedById);
        });

        model.Entity<Movie>(movie =>
        {
            movie.ToTable("movies");
            movie.Property(m => m.Id).HasColumnName("id");
            movie.Property(m => m.Title).HasColumnName("title").HasMaxLength(200);
            movie.Property(m => m.Watched).HasColumnName("watched").HasDefaultValue(false);
            movie.Property(m => m.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            movie.Property(m => m.AddedById).HasColumnName("added_by_id");
            movie.HasOne(m => m.AddedBy).WithMany().HasForeignKey(m => m.AddedById).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
