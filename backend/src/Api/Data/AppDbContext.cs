using Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Genre>(e =>
        {
            e.Property(g => g.Name).HasMaxLength(80);
            e.HasIndex(g => g.Name).IsUnique();
        });

        builder.Entity<Game>(e =>
        {
            e.Property(g => g.Name).HasMaxLength(200);
            e.HasIndex(g => new { g.Name, g.ReleaseYear }).IsUnique();
            e.HasOne(g => g.Genre)
                .WithMany(genre => genre.Games)
                .HasForeignKey(g => g.GenreId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Category>(e =>
        {
            e.Property(c => c.Name).HasMaxLength(120);
            e.Property(c => c.Description).HasMaxLength(500);
            e.HasIndex(c => c.Name).IsUnique();
            e.HasOne(c => c.Genre)
                .WithMany(genre => genre.Categories)
                .HasForeignKey(c => c.GenreId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}