using System.Globalization;

namespace MyDesktopApplication.Core.Exchange;

public enum BackupFormat
{
    Json,
    Sqlite
}

public static class BackupFormatExtensions
{
    public static string GetExtension(this BackupFormat format) => format switch
    {
        BackupFormat.Json => "json",
        _ => "db"
    };

    public static string CreateFileName(this BackupFormat format, DateTimeOffset now)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"countryquiz-data-{now.UtcDateTime:yyyy-MM-dd-HH-mm-ss}.{format.GetExtension()}");
}
