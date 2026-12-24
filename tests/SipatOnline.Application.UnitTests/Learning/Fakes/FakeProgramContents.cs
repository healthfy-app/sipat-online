using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The content of the one training the test changes: until when it can be taken, how its days open and the cover it got.</summary>
internal sealed class FakeProgramContents(List<string>? journal = null) : IProgramContents
{
    public TrainingSchedule Schedule { get; set; } = new(null, false);

    /// <summary>Those of the trainings that are only read, by their content.</summary>
    public Dictionary<Guid, TrainingSchedule> Others { get; } = [];

    /// <summary>Whose cover went to whom.</summary>
    public List<(Guid From, Guid To)> Covers { get; } = [];

    /// <summary>What goes wrong with a cover; null, it is copied.</summary>
    public Exception? CoverFails { get; set; }

    public Task<TrainingSchedule> ScheduleAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(Others.GetValueOrDefault(courseId, Schedule));

    public Task SetScheduleAsync(Guid courseId, DateOnly? endsOn, bool opensByDay, CancellationToken cancellationToken)
    {
        Schedule = new TrainingSchedule(endsOn, opensByDay);
        return Task.CompletedTask;
    }

    public Task<bool> IsTemplateAsync(Guid courseId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<ProgramContent?> FindTemplateAsync(Guid courseId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task CopyCoverAsync(Guid fromCourseId, Guid toCourseId, CancellationToken cancellationToken)
    {
        if (CoverFails is { } failure) throw failure;
        journal?.Add("course:cover");
        Covers.Add((fromCourseId, toCourseId));
        return Task.CompletedTask;
    }
}
