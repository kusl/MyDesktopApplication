using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Serialization;

namespace MyDesktopApplication.Infrastructure.Data;

public sealed class ContextSnapshotConverter : ValueConverter<ContextSnapshot, string>
{
    public ContextSnapshotConverter()
        : base(snapshot => HistoryJson.SerializeContext(snapshot), json => HistoryJson.DeserializeContext(json))
    {
    }
}
