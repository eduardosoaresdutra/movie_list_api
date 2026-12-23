using Microsoft.EntityFrameworkCore;

namespace MovieList.Api.Data;

public class User
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public required string NormalizedUsername { get; set; }
    public string PasswordHash { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

public class Movie
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public bool Watched { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int AddedById { get; set; }
    public User AddedBy { get; set; } = null!;
}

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
