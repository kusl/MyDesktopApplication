namespace MyDesktopApplication.Core.Exchange;

public static class SqliteFileSignature
{
    public const int MinimumFileLength = 512;

    private static ReadOnlySpan<byte> Header => "SQLite format 3\0"u8;

    public static bool Matches(ReadOnlySpan<byte> content) => content.StartsWith(Header);
}
