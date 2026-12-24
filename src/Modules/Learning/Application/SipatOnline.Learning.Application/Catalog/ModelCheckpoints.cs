using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// The games in the middle of a video that come from the operation's models: those of the oldest model that has any for it.
/// A video that arrives in a company's training brings them, so the company starts from what the operation prepared and
/// then has its own.
/// </summary>
public sealed class ModelCheckpoints(ITrainingCheckpoints checkpoints)
{
    /// <summary>Gives the videos just added to a training the ones they have in the models (not saved yet).</summary>
    public async Task BringAsync(Guid courseId, IReadOnlyCollection<Guid> addedVideoIds, CancellationToken cancellationToken)
    {
        if (addedVideoIds.Count == 0) return;
        var brought = (await checkpoints.InModelsAsync(addedVideoIds, cancellationToken)).GroupBy(stop => stop.VideoId).ToDictionary(stops => stops.Key, OfOldest);
        if (brought.Count > 0) await checkpoints.SetAsync(courseId, brought, cancellationToken);
    }

    private static IReadOnlyList<VideoCheckpoint> OfOldest(IEnumerable<ModelCheckpoint> stops)
    {
        var ordered = stops.OrderBy(stop => stop.ModelCreatedAt).ThenBy(stop => stop.ModelId).ThenBy(stop => stop.Checkpoint.TimeMilliseconds).ToArray();
        return [.. ordered.TakeWhile(stop => stop.ModelId == ordered[0].ModelId).Select(stop => stop.Checkpoint)];
    }
}
