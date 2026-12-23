using System.Text.Json;
using SipatOnline.Infrastructure.Persistence.Learning;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>The content of a delivered day in its row.</summary>
internal static class FrozenContent
{
    public static string Write(LearningContentSnapshot content) => JsonSerializer.Serialize(content, SnapshotJson.Options);

    /// <summary>Null when it cannot be read whole: no change can be worked out from it.</summary>
    public static LearningContentSnapshot? Read(string? kept)
    {
        try
        {
            var content = kept is null ? null : JsonSerializer.Deserialize<LearningContentSnapshot>(kept, SnapshotJson.Options);
            return content?.Placements is null || content.Videos is null || content.Videos.Any(video => video?.Checkpoints is null) ? null : content;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
