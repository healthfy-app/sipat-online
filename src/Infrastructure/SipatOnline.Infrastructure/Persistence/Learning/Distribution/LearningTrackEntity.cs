namespace SipatOnline.Infrastructure.Persistence.Learning.Distribution;

public sealed class LearningTrackEntity
{
    public Guid Id { get; set; }
    public Guid? SourceCourseId { get; set; }

    public Guid TenantId { get; set; }

    public Guid SipatEventId { get; set; }

    /// <summary>Day of the SIPAT program this course sits in (null when it was distributed on its own).</summary>
    public string? DayTitle { get; set; }

    public int? DayPosition { get; set; }

    public DateOnly? DayDate { get; set; }

    /// <summary>The date the day opens on, in a training whose days open each on its own; null when it is open since it was delivered.</summary>
    public DateOnly? OpensOn { get; set; }

    public int? CoursePosition { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid? CurrentRevisionId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
