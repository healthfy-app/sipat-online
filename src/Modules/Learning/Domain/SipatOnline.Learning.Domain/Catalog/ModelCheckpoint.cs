namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>A game in the middle of a video, as one of the operation's models has it.</summary>
public sealed record ModelCheckpoint(Guid VideoId, Guid ModelId, DateTimeOffset ModelCreatedAt, VideoCheckpoint Checkpoint)
{
    /// <summary>Of the games several models have in the same video, those of the oldest one, in the order they stop it.</summary>
    public static IReadOnlyList<VideoCheckpoint> OfOldest(IEnumerable<ModelCheckpoint> stops)
    {
        var ordered = stops.OrderBy(stop => stop.ModelCreatedAt).ThenBy(stop => stop.ModelId).ThenBy(stop => stop.Checkpoint.TimeMilliseconds).ToArray();
        return [.. ordered.TakeWhile(stop => stop.ModelId == ordered[0].ModelId).Select(stop => stop.Checkpoint)];
    }
}
