using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>What each training holds, in memory; every change goes to the journal.</summary>
internal sealed class FakeGrids(List<string> journal) : ITrainingGrids
{
    public Dictionary<Guid, TrainingGrid> Kept { get; } = [];

    /// <summary>What another person ends up doing to the training while this one waits for their turn, at the first hold.</summary>
    public Action? WhileWaiting { get; set; }

    public Task<TrainingGrid> FindAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(Kept.GetValueOrDefault(courseId, TrainingGrid.Empty));

    public Task<IReadOnlySet<Guid>> TakenAsync(Guid courseId, IReadOnlyCollection<Guid> lessonIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<Guid>>(
            Kept.Where(grid => grid.Key != courseId).SelectMany(grid => grid.Value.Lessons).Select(lesson => lesson.Id).Intersect(lessonIds).ToHashSet());

    public Task HoldAsync(Guid courseId, CancellationToken cancellationToken)
    {
        journal.Add("course:held");
        var other = WhileWaiting;
        WhileWaiting = null;
        other?.Invoke();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Guid>> ChangeAsync(Guid courseId, Func<TrainingGrid, TrainingGrid> change, CancellationToken cancellationToken)
    {
        journal.Add("course:grid");
        var before = Kept.GetValueOrDefault(courseId, TrainingGrid.Empty);
        var after = Kept[courseId] = change(before);
        return Task.FromResult<IReadOnlyList<Guid>>([.. after.Videos.Select(video => video.VideoId).Except(before.Videos.Select(video => video.VideoId))]);
    }
}
