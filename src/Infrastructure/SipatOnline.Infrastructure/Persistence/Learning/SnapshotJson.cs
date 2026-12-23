using System.Text.Json;

namespace SipatOnline.Infrastructure.Persistence.Learning;

/// <summary>How the snapshots of a delivered day and of an issued certificate are written in their rows, and read back.</summary>
public static class SnapshotJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web);
}
