using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The videos of a training, in this order. Each stays in the lesson it was in.</summary>
public sealed class SetCourseVideos(CatalogAccess access, CourseVideoRules rules, ICourseContentStore contents, CourseChanges changes)
    : IUseCase<SetCourseVideosCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(SetCourseVideosCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (command.VideoIds is not { } videoIds) return CatalogErrors.VideosRepeated;
        if (await rules.RefuseAsync(command.CourseId, videoIds, cancellationToken) is { } refused) return refused;

        return await changes.RunAsync(command.CourseId, "learning.platform_course.videos_changed",
            token => contents.SetVideosAsync(command.CourseId, videoIds, token), CatalogErrors.ListedVideoNotFound, cancellationToken);
    }
}
