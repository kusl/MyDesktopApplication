using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MyDesktopApplication.Core.Time;

namespace MyDesktopApplication.Infrastructure.Data;

public sealed class UtcTimestampConverter : ValueConverter<DateTimeOffset, string>
{
    public UtcTimestampConverter()
        : base(value => UtcTimestamp.Format(value), text => UtcTimestamp.Parse(text))
    {
    }
}
