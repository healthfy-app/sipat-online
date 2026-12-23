using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// Changes the details of a training's content and, in the same transaction, the name of the company's training that
/// carries it: one name, never one in each place.
/// </summary>
public sealed class UpdateCourseDetails(
    CatalogAccess access, ICourseReads courses, ICourseStore store, ICourseTrainingTitles titles, AuditedChange changes)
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

        if (await courses.FindAsync(command.CourseId, cancellationToken) is not { } course) return CatalogErrors.CourseNotFound;
        if (status == PlatformCourseStatus.Published && course.Videos.Count == 0) return CatalogErrors.PublishRequiresVideo;

        var details = new CourseDetails(
            text.Value.Title, text.Value.Description, status, command.GamificationEnabled, gameType ?? course.GameType);
        return await changes.RunAsync(
            async token =>
            {
                // the training first, then its content: the order in which saving its days takes them, so neither waits for the other forever
                await titles.FollowAsync(course.Id, details.Title, token);
                if (!await store.UpdateAsync(course.Id, details, token)) return CatalogErrors.CourseNotFound;
                return Result<PlatformCourse>.Success(course with
                {
                    Title = details.Title,
                    Description = details.Description,
                    Status = details.Status,
                    GamificationEnabled = details.GamificationEnabled,
                    GameType = details.GameType
                });
            },
            _ => access.Line("learning.platform_course.updated", "platform_course", course.Id),
            cancellationToken);
    }
}
