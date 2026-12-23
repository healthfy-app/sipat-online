using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Games;

/// <summary>A game between the videos of a training: it opens after this many of them.</summary>
public sealed record CourseModulePlacementDto(Guid ModuleId, int AfterVideoCount)
{
    public static CourseModulePlacementDto From(CourseModulePlacement placement) => new(placement.ModuleId, placement.AfterVideoCount);
}
