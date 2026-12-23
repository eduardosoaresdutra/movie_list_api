using Microsoft.EntityFrameworkCore;
using MovieList.Domain;

namespace MovieList.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const string UniqueEmail = "IX_users_normalized_email";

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
            user.Property(u => u.Email).HasColumnName("email").HasMaxLength(254);
            user.Property(u => u.NormalizedEmail).HasColumnName("normalized_email").HasMaxLength(254);
            user.Property(u => u.PasswordHash).HasColumnName("password_hash");
            user.Property(u => u.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            user.Property(u => u.FailedSignIns).HasColumnName("failed_sign_ins").HasDefaultValue(0);
            user.Property(u => u.LockedUntil).HasColumnName("locked_until");
            user.HasIndex(u => u.NormalizedUsername).IsUnique();
            user.HasIndex(u => u.NormalizedEmail).IsUnique().HasDatabaseName(UniqueEmail);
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
            movie.Property(m => m.GroupId).HasColumnName("group_id");
            movie.Property(m => m.Description).HasColumnName("description").HasMaxLength(2000);
            movie.Property(m => m.Genre).HasColumnName("genre").HasMaxLength(20).HasConversion<string>();
            movie.Property(m => m.ImageType).HasColumnName("image_type").HasMaxLength(20);
            movie.Ignore(m => m.AverageVote);
            movie.Property(m => m.Watched).HasColumnName("watched").HasDefaultValue(false);
            movie.Property(m => m.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            movie.Property(m => m.AddedById).HasColumnName("added_by_id");
            movie.HasOne(m => m.AddedBy).WithMany().HasForeignKey(m => m.AddedById).OnDelete(DeleteBehavior.Restrict);
            movie.HasOne<Group>().WithMany().HasForeignKey(m => m.GroupId);
            movie.HasMany(m => m.Votes).WithOne().HasForeignKey(v => v.MovieId);
            movie.HasOne(m => m.Image).WithOne().HasForeignKey<MovieImage>(i => i.MovieId);
        });

        model.Entity<Vote>(vote =>
        {
            vote.ToTable("votes", table => table.HasCheckConstraint("CK_votes_score", "score BETWEEN 0 AND 5"));
            vote.HasKey(v => new { v.MovieId, v.UserId });
            vote.Property(v => v.MovieId).HasColumnName("movie_id");
            vote.Property(v => v.UserId).HasColumnName("user_id");
            vote.Property(v => v.Score).HasColumnName("score");
            vote.HasOne<User>().WithMany().HasForeignKey(v => v.UserId);
        });

        // A table of its own, so listing movies never loads the pictures.
        model.Entity<MovieImage>(image =>
        {
            image.ToTable("movie_images");
            image.HasKey(i => i.MovieId);
            image.Property(i => i.MovieId).HasColumnName("movie_id");
            image.Property(i => i.Content).HasColumnName("content");
        });
    }
}
