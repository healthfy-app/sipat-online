using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>What a training holds: its lessons in order, each with its videos.</summary>
public sealed class SetCourseStructure(CatalogAccess access, CourseVideoRules rules, ICourseContentStore contents, CourseChanges changes)
    : IUseCase<SetCourseStructureCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(SetCourseStructureCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingGrid, command.CourseId);
        if (!permission.IsSuccess) return permission.Error;
        var lessons = LessonRules.Clean(command.Lessons);
        if (!lessons.IsSuccess) return lessons.Error;
        var videoIds = lessons.Value.SelectMany(lesson => lesson.Videos).Select(video => video.VideoId).ToArray();
        if (await rules.RefuseAsync(command.CourseId, videoIds, cancellationToken) is { } refused) return refused;

        return await changes.RunAsync(command.CourseId, "learning.platform_course.structure_changed",
            token => contents.SetStructureAsync(command.CourseId, lessons.Value, token), CatalogErrors.ListedVideoNotFound, cancellationToken);
    }
}
