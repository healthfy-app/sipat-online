using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The content of the one training of the test: until when it can be taken and how its days open.</summary>
internal sealed class FakeProgramContents : IProgramContents
{
    public TrainingSchedule Schedule { get; set; } = new(null, false);

    public Task<TrainingSchedule> ScheduleAsync(Guid courseId, CancellationToken cancellationToken) => Task.FromResult(Schedule);

    public Task SetScheduleAsync(Guid courseId, DateOnly? endsOn, bool opensByDay, CancellationToken cancellationToken)
    {
        Schedule = new TrainingSchedule(endsOn, opensByDay);
        return Task.CompletedTask;
    }

    public Task<bool> IsTemplateAsync(Guid courseId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<ProgramContent?> FindTemplateAsync(Guid courseId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task CopyCoverAsync(Guid fromCourseId, Guid toCourseId, CancellationToken cancellationToken) => throw new NotSupportedException();
}
