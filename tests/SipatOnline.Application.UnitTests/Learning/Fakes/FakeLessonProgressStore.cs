using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>One person's progress in one video. <paramref name="journal"/> tells the order of what was done.</summary>
internal sealed class FakeLessonProgressStore(List<string> journal) : ILessonProgressStore
{
    public LearningProgress? Kept { get; set; }

    /// <summary>What another request creates at the very moment this one does.</summary>
    public LearningProgress? CreatedByAnother { get; init; }

    public Task<LearningProgress?> HoldAsync(TenantId tenantId, Guid participantId, Guid lessonId, CancellationToken cancellationToken)
    {
        journal.Add("hold");
        return Task.FromResult(Kept);
    }

    /// <summary>The video left the day while its page was open.</summary>
    public bool LeftTheDay { get; init; }

    public Task HoldDayAsync(Guid trackId, CancellationToken cancellationToken)
    {
        journal.Add("day");
        return Task.CompletedTask;
    }

    public Task<bool> TryAddAsync(LearningProgress progress, CancellationToken cancellationToken)
    {
        journal.Add("add");
        if (LeftTheDay) return Task.FromResult(false);
        Kept = CreatedByAnother ?? progress;
        return Task.FromResult(CreatedByAnother is null);
    }

    public void Save(LearningProgress progress)
    {
        journal.Add("save");
        Kept = progress;
    }
}
