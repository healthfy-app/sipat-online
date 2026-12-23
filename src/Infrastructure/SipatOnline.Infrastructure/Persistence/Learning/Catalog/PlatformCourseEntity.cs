namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlatformCourseEntity
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public int Status { get; set; }

    public bool GamificationEnabled { get; set; }

    public int GameType { get; set; }

    public string? CoverContentType { get; set; }

    public DateTimeOffset? CoverUpdatedAt { get; set; }

    public Guid? CategoryId { get; set; }

    /// <summary>The company the training belongs to; null for a model of the operation (Conteúdo).</summary>
    public Guid? TenantId { get; set; }

    /// <summary>A model offered whole as a ready SIPAT (what a Bronze company picks). Only on models.</summary>
    public bool IsReadySipat { get; set; }

    /// <summary>The last day the training can be taken, when it runs past its last day; null ends with the last day.</summary>
    public DateOnly? EndsOn { get; set; }

    /// <summary>The days open to the participants each on its own date; otherwise all of them are open since the training is published.</summary>
    public bool OpensByDay { get; set; }

    public ICollection<PlatformCourseVideoLinkEntity> VideoLinks { get; set; } = [];

    public ICollection<PlatformCourseModuleLinkEntity> ModuleLinks { get; set; } = [];

    public ICollection<PlatformCourseLessonEntity> Lessons { get; set; } = [];
}
