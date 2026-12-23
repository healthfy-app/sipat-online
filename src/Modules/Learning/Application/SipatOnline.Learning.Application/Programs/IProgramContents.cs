namespace SipatOnline.Learning.Application.Programs;

/// <summary>The content of a training: its limit date, how its days open, its cover.</summary>
public interface IProgramContents
{
    /// <summary>A template is a content of the operation, of no company.</summary>
    Task<bool> IsTemplateAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>The content; a template only when asked for one.</summary>
    Task<ProgramContent?> FindAsync(Guid courseId, bool template, CancellationToken cancellationToken);

    /// <summary>Its limit date and how its days open, kept by the commit of the caller's transaction.</summary>
    Task SetScheduleAsync(Guid courseId, DateOnly? endsOn, bool opensByDay, CancellationToken cancellationToken);

    Task<TrainingSchedule> ScheduleAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>The cover of one training for another that has none, kept by the commit of the caller's transaction.</summary>
    Task CopyCoverAsync(Guid fromCourseId, Guid toCourseId, CancellationToken cancellationToken);
}
