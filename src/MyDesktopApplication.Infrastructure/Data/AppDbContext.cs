using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public AppDbContext() : base(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlite("Data Source=app.db")
        .Options)
    {
    }

    public DbSet<GameState> GameStates => Set<GameState>();
    public DbSet<SwipeVote> SwipeVotes => Set<SwipeVote>();
    public DbSet<MatchVote> MatchVotes => Set<MatchVote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<GameState>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.Property(e => e.SelectedQuestionType)
                .HasConversion<string?>()
                .HasMaxLength(50);
        });

        modelBuilder.Entity<SwipeVote>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.CountryCode).IsRequired().HasMaxLength(8);
            entity.HasIndex(e => new { e.UserId, e.VotedAt });
        });

        modelBuilder.Entity<MatchVote>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.WinnerCode).IsRequired().HasMaxLength(8);
            entity.Property(e => e.LoserCode).IsRequired().HasMaxLength(8);
            entity.HasIndex(e => new { e.UserId, e.VotedAt });
        });
    }
}
