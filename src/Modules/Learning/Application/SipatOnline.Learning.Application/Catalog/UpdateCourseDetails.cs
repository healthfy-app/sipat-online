using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// Changes the details of a training's content and, in the same transaction, the name of the company's training that
/// carries it: one name, never one in each place. Whoever may change it is <see cref="PlatformCourses"/>'s to say.
/// </summary>
public sealed class UpdateCourseDetails(PlatformCourses courses, ICourseTrainingTitles titles, IApplicationUnitOfWork unitOfWork)
    : IUseCase<UpdateCourseDetailsCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(UpdateCourseDetailsCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var updated = await courses.UpdateAsync(command.CourseId, command.Title, command.Description, command.Status,
            command.GamificationEnabled, command.GameType, cancellationToken);
        if (!updated.IsSuccess) return updated;

        // one name: a company's training carries its content's
        await titles.FollowAsync(command.CourseId, updated.Value.Title, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return updated;
    }
}
