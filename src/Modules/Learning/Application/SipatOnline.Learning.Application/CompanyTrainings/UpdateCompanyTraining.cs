using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>The name and the description of a company's training. Its status and its game setting are the operation's, and stay.</summary>
public sealed class UpdateCompanyTraining(CompanyTrainingDoor door, ICourseReads courses, IUseCase<UpdateCourseDetailsCommand, PlatformCourse> update)
    : IUseCase<UpdateCompanyTrainingCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(UpdateCompanyTrainingCommand command, CancellationToken cancellationToken)
    {
        var open = await door.EnterAsync(command.CourseId, TrainingNeed.EditDetails, cancellationToken);
        if (!open.IsSuccess) return open.Error;
        if (await courses.FindAsync(command.CourseId, cancellationToken) is not { } course) return CatalogErrors.CourseNotFound;
        return await update.HandleAsync(
            new UpdateCourseDetailsCommand(course.Id, command.Title, command.Description, course.Status, course.GamificationEnabled),
            cancellationToken);
    }
}
