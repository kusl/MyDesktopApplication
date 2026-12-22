namespace MyDesktopApplication.Integration.Tests;

internal static class FirstVersionDatabase
{
    public const string MatchingJsonExport =
        """
        {
          "Version": 1,
          "ExportedAt": "2026-03-05T00:00:00Z",
          "UserId": "default",
          "SwipeVotes": [
            { "CountryCode": "FRA", "Liked": true, "VotedAt": "2026-03-04T05:06:07.1234567Z" },
            { "CountryCode": "DEU", "Liked": false, "VotedAt": "2026-03-04T05:06:08Z" }
          ],
          "MatchVotes": [ { "WinnerCode": "FRA", "LoserCode": "DEU", "VotedAt": "2026-03-04T05:06:09.5Z" } ]
        }
        """;

    private const string Script =
        """
        CREATE TABLE "GameStates" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_GameStates" PRIMARY KEY,
            "UserId" TEXT NOT NULL,
            "CurrentScore" INTEGER NOT NULL,
            "HighScore" INTEGER NOT NULL,
            "CurrentStreak" INTEGER NOT NULL,
            "BestStreak" INTEGER NOT NULL,
            "TotalCorrect" INTEGER NOT NULL,
            "TotalAnswered" INTEGER NOT NULL,
            "SelectedQuestionType" TEXT NULL,
            "CreatedAt" TEXT NOT NULL,
            "UpdatedAt" TEXT NOT NULL
        );
        CREATE UNIQUE INDEX "IX_GameStates_UserId" ON "GameStates" ("UserId");
        CREATE TABLE "SwipeVotes" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_SwipeVotes" PRIMARY KEY,
            "CreatedAt" TEXT NOT NULL,
            "UpdatedAt" TEXT NOT NULL,
            "UserId" TEXT NOT NULL,
            "CountryCode" TEXT NOT NULL,
            "Liked" INTEGER NOT NULL,
            "VotedAt" TEXT NOT NULL
        );
        CREATE TABLE "MatchVotes" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_MatchVotes" PRIMARY KEY,
            "CreatedAt" TEXT NOT NULL,
            "UpdatedAt" TEXT NOT NULL,
            "UserId" TEXT NOT NULL,
            "WinnerCode" TEXT NOT NULL,
            "LoserCode" TEXT NOT NULL,
            "VotedAt" TEXT NOT NULL
        );
        INSERT INTO "GameStates" VALUES (
            '3F2504E0-4F89-41D3-9A0C-0305E82C3301', 'default', 3, 8, 1, 6, 30, 40, 'Hdi',
            '2026-03-01 00:00:00', '2026-03-04 05:06:07.1');
        INSERT INTO "SwipeVotes" VALUES
            ('6BA7B810-9DAD-41D1-80B4-00C04FD430C8', '2026-03-04 05:06:07.1234567', '2026-03-04 05:06:07.1234567',
             'default', 'FRA', 1, '2026-03-04 05:06:07.1234567'),
            ('6BA7B811-9DAD-41D1-80B4-00C04FD430C8', '2026-03-04 05:06:08', '2026-03-04 05:06:08',
             'default', 'DEU', 0, '2026-03-04 05:06:08');
        INSERT INTO "MatchVotes" VALUES
            ('6BA7B812-9DAD-41D1-80B4-00C04FD430C8', '2026-03-04 05:06:09.5', '2026-03-04 05:06:09.5',
             'default', 'FRA', 'DEU', '2026-03-04 05:06:09.5');
        """;

    public static TestDatabase Create()
    {
        var database = new TestDatabase(initialize: false);
        database.Execute(Script);
        return database;
    }
}
