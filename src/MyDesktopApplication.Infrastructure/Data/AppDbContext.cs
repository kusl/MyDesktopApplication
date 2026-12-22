using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Infrastructure.Data;

public class AppDbContext : DbContext
{
    private const int UserIdLength = 100;
    private const int CodeLength = 8;
    private const int EnumLength = 50;

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<GameState> GameStates => Set<GameState>();
    public DbSet<QuizAnswer> QuizAnswers => Set<QuizAnswer>();
    public DbSet<SwipeVote> SwipeVotes => Set<SwipeVote>();
    public DbSet<MatchVote> MatchVotes => Set<MatchVote>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTimestampConverter>();
        configurationBuilder.Properties<ContextSnapshot>().HaveConversion<ContextSnapshotConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<GameState>(entity =>
        {
            ConfigureKey(entity);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(UserIdLength);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.Property(e => e.SelectedQuestionType).HasConversion<string?>().HasMaxLength(EnumLength);
        });

        modelBuilder.Entity<AppSettings>(entity =>
        {
            ConfigureKey(entity);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(UserIdLength);
            entity.HasIndex(e => e.UserId).IsUnique();
        });

        modelBuilder.Entity<QuizAnswer>(entity =>
        {
            ConfigureEvent(entity);
            entity.Property(e => e.QuestionType).HasConversion<string>().HasMaxLength(EnumLength);
            entity.Property(e => e.Country1Code).IsRequired().HasMaxLength(CodeLength);
            entity.Property(e => e.Country2Code).IsRequired().HasMaxLength(CodeLength);
            entity.Property(e => e.SelectedCode).IsRequired().HasMaxLength(CodeLength);
            entity.Property(e => e.CorrectCode).IsRequired().HasMaxLength(CodeLength);
            entity.HasIndex(e => new { e.UserId, e.AnsweredAt });
        });

        modelBuilder.Entity<SwipeVote>(entity =>
        {
            ConfigureEvent(entity);
            entity.Property(e => e.CountryCode).IsRequired().HasMaxLength(CodeLength);
            entity.HasIndex(e => new { e.UserId, e.VotedAt });
        });

        modelBuilder.Entity<MatchVote>(entity =>
        {
            ConfigureEvent(entity);
            entity.Property(e => e.WinnerCode).IsRequired().HasMaxLength(CodeLength);
            entity.Property(e => e.LoserCode).IsRequired().HasMaxLength(CodeLength);
            entity.HasIndex(e => new { e.UserId, e.VotedAt });
        });
    }

    private static void ConfigureKey<TEntity>(EntityTypeBuilder<TEntity> entity) where TEntity : EntityBase
    {
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).ValueGeneratedNever();
    }

    private static void ConfigureEvent<TEvent>(EntityTypeBuilder<TEvent> entity) where TEvent : UserEvent
    {
        ConfigureKey(entity);
        entity.Property(e => e.UserId).IsRequired().HasMaxLength(UserIdLength);
        entity.Property(e => e.Context).IsRequired(false);
        entity.Ignore(e => e.OccurredAt);
    }
}
