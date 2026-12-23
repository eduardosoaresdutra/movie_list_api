using Microsoft.EntityFrameworkCore;
using MovieList.Domain;

namespace MovieList.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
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
