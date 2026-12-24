using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// Changes the details of a training's content and, in the same transaction, the name of the company's training that
/// carries it: one name, never one in each place.
/// </summary>
public sealed class UpdateCourseDetails(CatalogAccess access, ICourseStore store, ICourseTrainingTitles titles, CourseChanges changes)
    : IUseCase<UpdateCourseDetailsCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(UpdateCourseDetailsCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingDetails, command.CourseId);
        if (!permission.IsSuccess) return permission.Error;
        if (command.Status is not { } status) return CatalogErrors.StatusInvalid;
        var gameType = GameTypes.Of(command.GameType);
        if (gameType is null && !string.IsNullOrWhiteSpace(command.GameType)) return GameErrors.TypeInvalid;
        var text = CourseText.Clean(command.Title, command.Description);
        if (!text.IsSuccess) return text.Error;

        return await changes.RunAsync(command.CourseId, "learning.platform_course.updated",
            async (course, token) =>
            {
                if (status == PlatformCourseStatus.Published && course.Videos.Count == 0) return CatalogErrors.PublishRequiresVideo;
                await titles.FollowAsync(course.Id, text.Value.Title, token);
                var details = new CourseDetails(
                    text.Value.Title, text.Value.Description, status, command.GamificationEnabled, gameType ?? course.GameType);
                return await store.UpdateAsync(course.Id, details, token) ? Done.Success : CatalogErrors.CourseNotFound;
            }, cancellationToken);
    }
}
