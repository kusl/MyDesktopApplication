using System.Text.Json;
using System.Text.Json.Serialization;
using MyDesktopApplication.Core.Time;

namespace MyDesktopApplication.Core.Serialization;

public sealed class UtcDateTimeOffsetJsonConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
        return UtcTimestamp.TryParse(text, out var value)
            ? value
            : throw new JsonException("Expected an ISO 8601 timestamp.");
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options)
        => writer.WriteStringValue(UtcTimestamp.Format(value));
}
