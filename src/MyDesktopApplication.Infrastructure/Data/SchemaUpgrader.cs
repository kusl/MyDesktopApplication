using System.Globalization;
using Microsoft.Data.Sqlite;
using MyDesktopApplication.Core.Identity;
using MyDesktopApplication.Core.Time;

namespace MyDesktopApplication.Infrastructure.Data;

internal static class SchemaUpgrader
{
    public const int CurrentVersion = 2;

    private static readonly string[] CreateStatements =
    [
        """
        CREATE TABLE IF NOT EXISTS "SwipeVotes" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_SwipeVotes" PRIMARY KEY,
            "CreatedAt" TEXT NOT NULL,
            "UpdatedAt" TEXT NOT NULL,
            "UserId" TEXT NOT NULL,
            "Context" TEXT NULL,
            "CountryCode" TEXT NOT NULL,
            "Liked" INTEGER NOT NULL,
            "VotedAt" TEXT NOT NULL
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS "MatchVotes" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_MatchVotes" PRIMARY KEY,
            "CreatedAt" TEXT NOT NULL,
            "UpdatedAt" TEXT NOT NULL,
            "UserId" TEXT NOT NULL,
            "Context" TEXT NULL,
            "WinnerCode" TEXT NOT NULL,
            "LoserCode" TEXT NOT NULL,
            "VotedAt" TEXT NOT NULL
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS "QuizAnswers" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_QuizAnswers" PRIMARY KEY,
            "CreatedAt" TEXT NOT NULL,
            "UpdatedAt" TEXT NOT NULL,
            "UserId" TEXT NOT NULL,
            "Context" TEXT NULL,
            "QuestionType" TEXT NOT NULL,
            "Country1Code" TEXT NOT NULL,
            "Country2Code" TEXT NOT NULL,
            "SelectedCode" TEXT NOT NULL,
            "CorrectCode" TEXT NOT NULL,
            "IsCorrect" INTEGER NOT NULL,
            "AnsweredAt" TEXT NOT NULL
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS "AppSettings" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_AppSettings" PRIMARY KEY,
            "CreatedAt" TEXT NOT NULL,
            "UpdatedAt" TEXT NOT NULL,
            "UserId" TEXT NOT NULL,
            "SoundEnabled" INTEGER NOT NULL,
            "HapticsEnabled" INTEGER NOT NULL,
            "ReduceMotion" INTEGER NOT NULL,
            "CaptureContextEnabled" INTEGER NOT NULL,
            "PermissionsAsked" INTEGER NOT NULL
        )
        """,
        """CREATE INDEX IF NOT EXISTS "IX_SwipeVotes_UserId_VotedAt" ON "SwipeVotes" ("UserId", "VotedAt")""",
        """CREATE INDEX IF NOT EXISTS "IX_MatchVotes_UserId_VotedAt" ON "MatchVotes" ("UserId", "VotedAt")""",
        """CREATE INDEX IF NOT EXISTS "IX_QuizAnswers_UserId_AnsweredAt" ON "QuizAnswers" ("UserId", "AnsweredAt")""",
        """CREATE UNIQUE INDEX IF NOT EXISTS "IX_AppSettings_UserId" ON "AppSettings" ("UserId")"""
    ];

    private static readonly (string Table, string Column)[] TimestampColumns =
    [
        ("GameStates", "CreatedAt"),
        ("GameStates", "UpdatedAt"),
        ("SwipeVotes", "CreatedAt"),
        ("SwipeVotes", "UpdatedAt"),
        ("SwipeVotes", "VotedAt"),
        ("MatchVotes", "CreatedAt"),
        ("MatchVotes", "UpdatedAt"),
        ("MatchVotes", "VotedAt")
    ];

    public static int ReadVersion(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public static void Upgrade(SqliteConnection connection)
    {
        if (ReadVersion(connection) >= CurrentVersion)
            return;

        using var transaction = connection.BeginTransaction();

        foreach (var statement in CreateStatements)
            Execute(connection, statement);

        AddColumn(connection, "SwipeVotes", "Context", "TEXT NULL");
        AddColumn(connection, "MatchVotes", "Context", "TEXT NULL");
        AddColumn(connection, "GameStates", "LegacyCorrect", "INTEGER NOT NULL DEFAULT 0");
        if (AddColumn(connection, "GameStates", "LegacyAnswered", "INTEGER NOT NULL DEFAULT 0"))
            Execute(connection, """UPDATE "GameStates" SET "LegacyAnswered" = "TotalAnswered", "LegacyCorrect" = "TotalCorrect" """);

        foreach (var (table, column) in TimestampColumns)
            NormalizeTimestamps(connection, table, column);

        ReplaceIds(
            connection,
            """SELECT "Id", "VotedAt", "CountryCode", "Liked" FROM "SwipeVotes" WHERE substr("Id", 15, 1) <> '7'""",
            "SwipeVotes",
            row => LegacyEventIds.ForSwipe(row.GetString(2), row.GetBoolean(3), UtcTimestamp.Parse(row.GetString(1))));
        ReplaceIds(
            connection,
            """SELECT "Id", "VotedAt", "WinnerCode", "LoserCode" FROM "MatchVotes" WHERE substr("Id", 15, 1) <> '7'""",
            "MatchVotes",
            row => LegacyEventIds.ForMatch(row.GetString(2), row.GetString(3), UtcTimestamp.Parse(row.GetString(1))));
        ReplaceIds(
            connection,
            """SELECT "Id", "CreatedAt", "UserId" FROM "GameStates" WHERE substr("Id", 15, 1) <> '7'""",
            "GameStates",
            row => LegacyEventIds.ForGameState(row.GetString(2), UtcTimestamp.Parse(row.GetString(1))));

        Execute(connection, $"PRAGMA user_version = {CurrentVersion}");
        transaction.Commit();
    }

    private static bool AddColumn(SqliteConnection connection, string table, string column, string definition)
    {
        if (SqliteSchema.GetColumns(connection, table).Contains(column))
            return false;

        Execute(connection, $"""ALTER TABLE "{table}" ADD COLUMN "{column}" {definition}""");
        return true;
    }

    private static void NormalizeTimestamps(SqliteConnection connection, string table, string column)
        => Execute(
            connection,
            $"""
            UPDATE "{table}"
            SET "{column}" = substr(
                replace("{column}", ' ', 'T')
                    || CASE WHEN instr("{column}", '.') = 0 THEN '.' ELSE '' END
                    || '0000000', 1, 27) || 'Z'
            WHERE "{column}" NOT LIKE '%Z'
            """);

    private static void ReplaceIds(
        SqliteConnection connection,
        string select,
        string table,
        Func<SqliteDataReader, Guid> createId)
    {
        List<(string Old, Guid New)> replacements = [];
        using (var command = connection.CreateCommand())
        {
            command.CommandText = select;
            using var reader = command.ExecuteReader();
            while (reader.Read())
                replacements.Add((reader.GetString(0), createId(reader)));
        }

        using var update = connection.CreateCommand();
        update.CommandText = $"""UPDATE OR IGNORE "{table}" SET "Id" = $new WHERE "Id" = $old""";
        var newId = update.Parameters.Add("$new", SqliteType.Text);
        var oldId = update.Parameters.Add("$old", SqliteType.Text);
        foreach (var (old, replacement) in replacements)
        {
            newId.Value = replacement;
            oldId.Value = old;
            update.ExecuteNonQuery();
        }
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
