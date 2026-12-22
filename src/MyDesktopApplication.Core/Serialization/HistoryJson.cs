using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using MyDesktopApplication.Core.Context;

namespace MyDesktopApplication.Core.Serialization;

public static class HistoryJson
{
    public static JsonSerializerOptions Compact { get; } = Create(indented: false);

    public static JsonSerializerOptions Indented { get; } = Create(indented: true);

    public static string SerializeContext(ContextSnapshot snapshot) => JsonSerializer.Serialize(snapshot, Compact);

    public static ContextSnapshot DeserializeContext(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ContextSnapshot>(json, Compact) ?? Unreadable();
        }
        catch (Exception ex) when (IsFormatError(ex))
        {
            return Unreadable();
        }
    }

    public static bool IsFormatError(Exception exception)
        => exception is JsonException or ArgumentException or NotSupportedException or TargetInvocationException;

    private static ContextSnapshot Unreadable()
        => ContextSnapshot.Missing(Guid.Empty, DateTimeOffset.UnixEpoch, CaptureStatus.Error);

    private static JsonSerializerOptions Create(bool indented) => new(JsonSerializerDefaults.Web)
    {
        WriteIndented = indented,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new UtcDateTimeOffsetJsonConverter(), new JsonStringEnumConverter() }
    };
}
