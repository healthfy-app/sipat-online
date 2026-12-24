using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The games in the middle of the videos of each training, and the ones the operation's models have; every change goes to the journal.</summary>
internal sealed class FakeCheckpoints(List<string> journal) : ITrainingCheckpoints
{
    public Dictionary<Guid, Dictionary<Guid, IReadOnlyList<VideoCheckpoint>>> Kept { get; } = [];

    public List<ModelCheckpoint> Models { get; } = [];

    /// <summary>Those of the videos of a training.</summary>
    public Dictionary<Guid, IReadOnlyList<VideoCheckpoint>> Of(Guid courseId) => Kept.TryGetValue(courseId, out var its) ? its : Kept[courseId] = [];

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<VideoCheckpoint>>> InAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<VideoCheckpoint>>>(Of(courseId));

    public Task<IReadOnlyList<ModelCheckpoint>> InModelsAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ModelCheckpoint>>([.. Models.Where(stop => videoIds.Contains(stop.VideoId))]);

    public Task SetAsync(Guid courseId, IReadOnlyDictionary<Guid, IReadOnlyList<VideoCheckpoint>> checkpoints, CancellationToken cancellationToken)
    {
        journal.Add("course:stops");
        foreach (var (videoId, stops) in checkpoints) Of(courseId)[videoId] = stops;
        return Task.CompletedTask;
    }
}
