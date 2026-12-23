using SipatOnline.Infrastructure.Persistence.Learning.Games;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlatformCourseModuleLinkEntity
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid ModuleId { get; set; }

    public int AfterVideoCount { get; set; }

    public int Order { get; set; }

    public PlatformCourseEntity Course { get; set; } = null!;

    public GameModuleEntity Module { get; set; } = null!;
}
