using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The operation changes the details of a training's content. A kind of game that is not said stays as it was.</summary>
public sealed class UpdateCourseDetails(CatalogAccess access, CourseDetailsChange change) : IUseCase<UpdateCourseDetailsCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(UpdateCourseDetailsCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.TrainingDetails, command.CourseId);
        if (!permission.IsSuccess) return permission.Error;
        if (command.Status is not { } status) return CatalogErrors.StatusInvalid;
        var gameType = Choice.Of<GamificationGameType>(command.GameType);
        if (gameType is null && !string.IsNullOrWhiteSpace(command.GameType)) return GameErrors.TypeInvalid;
        var text = CourseText.Clean(command.Title, command.Description);
        if (!text.IsSuccess) return text.Error;

        return await change.RunAsync(command.CourseId,
            course => new CourseDetails(text.Value.Title, text.Value.Description, status, command.GamificationEnabled, gameType ?? course.GameType),
            cancellationToken);
    }
}
