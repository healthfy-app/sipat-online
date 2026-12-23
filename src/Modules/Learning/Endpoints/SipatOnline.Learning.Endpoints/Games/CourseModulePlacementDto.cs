using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Games;

/// <summary>A game between the videos of a training: it opens after this many of them, or opens a Título, before its first video.</summary>
public sealed record CourseModulePlacementDto(Guid ModuleId, int AfterVideoCount, Guid? OpensLessonId = null)
{
    public static CourseModulePlacementDto From(CourseModulePlacement placement) => new(placement.ModuleId, placement.AfterVideoCount, placement.OpensLessonId);
}
