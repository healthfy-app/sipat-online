using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Games;

public sealed record SetCourseModulesRequest(IReadOnlyList<CourseModulePlacementDto>? Items)
{
    internal IReadOnlyList<CourseModulePlacement>? ToPlacements() =>
        Items?.Select(item => new CourseModulePlacement(item.ModuleId, item.AfterVideoCount, item.OpensLessonId)).ToArray();
}
