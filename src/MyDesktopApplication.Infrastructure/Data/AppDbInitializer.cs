using Microsoft.EntityFrameworkCore;

namespace MyDesktopApplication.Infrastructure.Data;

public static class AppDbInitializer
{
    private static readonly string[] PatchStatements =
    [
        """
        CREATE TABLE IF NOT EXISTS "SwipeVotes" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_SwipeVotes" PRIMARY KEY,
            "CreatedAt" TEXT NOT NULL,
            "UpdatedAt" TEXT NOT NULL,
            "UserId" TEXT NOT NULL,
            "CountryCode" TEXT NOT NULL,
            "Liked" INTEGER NOT NULL,
            "VotedAt" TEXT NOT NULL
        )
        """,
        """CREATE INDEX IF NOT EXISTS "IX_SwipeVotes_UserId_VotedAt" ON "SwipeVotes" ("UserId", "VotedAt")""",
        """
        CREATE TABLE IF NOT EXISTS "MatchVotes" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_MatchVotes" PRIMARY KEY,
            "CreatedAt" TEXT NOT NULL,
            "UpdatedAt" TEXT NOT NULL,
            "UserId" TEXT NOT NULL,
            "WinnerCode" TEXT NOT NULL,
            "LoserCode" TEXT NOT NULL,
            "VotedAt" TEXT NOT NULL
        )
        """,
        """CREATE INDEX IF NOT EXISTS "IX_MatchVotes_UserId_VotedAt" ON "MatchVotes" ("UserId", "VotedAt")"""
    ];

    public static async Task InitializeAsync(AppDbContext context, CancellationToken ct = default)
    {
        await context.Database.EnsureCreatedAsync(ct);
        if (!context.Database.IsSqlite())
            return;
        foreach (var sql in PatchStatements)
            await context.Database.ExecuteSqlRawAsync(sql, ct);
    }

    public static void Initialize(AppDbContext context)
    {
        context.Database.EnsureCreated();
        if (!context.Database.IsSqlite())
            return;
        foreach (var sql in PatchStatements)
            context.Database.ExecuteSqlRaw(sql);
    }
}
