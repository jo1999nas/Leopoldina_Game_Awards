using Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;

namespace Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<AwardEdition> AwardEditions => Set<AwardEdition>();
    public DbSet<CategoryAward> CategoryAwards => Set<CategoryAward>();
    public DbSet<VotingRound> VotingRounds => Set<VotingRound>();
    public DbSet<RoundOption> RoundOptions => Set<RoundOption>();
    public DbSet<VoterParticipation> VoterParticipations => Set<VoterParticipation>();
    public DbSet<Ballot> Ballots => Set<Ballot>();
    public DbSet<BallotSelection> BallotSelections => Set<BallotSelection>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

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
                builder.Entity<AwardEdition>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120);
            e.HasIndex(x => x.Year).IsUnique();
        });

        builder.Entity<CategoryAward>(e =>
        {
            e.HasIndex(x => new { x.AwardEditionId, x.CategoryId }).IsUnique();
            e.HasOne(x => x.AwardEdition)
                .WithMany(ed => ed.CategoryAwards)
                .HasForeignKey(x => x.AwardEditionId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Category)
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VotingRound>(e =>
        {
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.CategoryAwardId, x.Type }).IsUnique();
            e.HasOne(x => x.CategoryAward)
                .WithMany(ca => ca.VotingRounds)
                .HasForeignKey(x => x.CategoryAwardId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RoundOption>(e =>
        {
            e.HasIndex(x => new { x.VotingRoundId, x.GameId }).IsUnique();
            e.HasAlternateKey(x => new { x.VotingRoundId, x.Id });
            e.HasOne(x => x.VotingRound)
                .WithMany(r => r.Options)
                .HasForeignKey(x => x.VotingRoundId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Game)
                .WithMany()
                .HasForeignKey(x => x.GameId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        
        builder.Entity<VoterParticipation>(e =>
        {
            e.HasIndex(x => new { x.VotingRoundId, x.UserId }).IsUnique();
            e.HasOne(x => x.VotingRound)
                .WithMany()
                .HasForeignKey(x => x.VotingRoundId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Ballot>(e =>
        {
            // Força o uso do Guid v4 aleatório gerado em C# (evita UUID v7 sequencial do Npgsql)
            e.Property(x => x.Id).ValueGeneratedNever();
            e.HasAlternateKey(x => new { x.Id, x.VotingRoundId });
            e.HasOne(x => x.VotingRound)
                .WithMany()
                .HasForeignKey(x => x.VotingRoundId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BallotSelection>(e =>
        {
            e.HasKey(x => new { x.BallotId, x.RoundOptionId });
            e.HasIndex(x => new { x.BallotId, x.Rank }).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_BallotSelections_Rank", "\"Rank\" BETWEEN 1 AND 5"));

            e.HasOne(x => x.Ballot)
                .WithMany(b => b.Selections)
                .HasForeignKey(x => new { x.BallotId, x.VotingRoundId })
                .HasPrincipalKey(b => new { b.Id, b.VotingRoundId })
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.RoundOption)
                .WithMany()
                .HasForeignKey(x => new { x.VotingRoundId, x.RoundOptionId })
                .HasPrincipalKey(o => new { o.VotingRoundId, o.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}