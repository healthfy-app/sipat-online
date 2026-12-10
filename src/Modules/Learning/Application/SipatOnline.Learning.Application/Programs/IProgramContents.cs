namespace SipatOnline.Learning.Application.Programs;

/// <summary>The content of a training: its limit date, how its days open, its cover.</summary>
public interface IProgramContents
{
    /// <summary>A template is a content of the operation, of no company.</summary>
    Task<bool> IsTemplateAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>The content, tracked; a template only when asked for one.</summary>
    Task<ProgramContent?> FindAsync(Guid courseId, bool template, CancellationToken cancellationToken);

    void SetSchedule(Guid courseId, DateOnly? endsOn, bool opensByDay);

    Task<TrainingSchedule> ScheduleAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>The cover of one training for another that has none (not saved yet).</summary>
    Task CopyCoverAsync(Guid fromCourseId, Guid toCourseId, CancellationToken cancellationToken);
}
