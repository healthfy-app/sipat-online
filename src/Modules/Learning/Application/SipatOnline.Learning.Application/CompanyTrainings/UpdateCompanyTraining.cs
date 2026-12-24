using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.CompanyTrainings;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>The name and the description of a company's training. Its status and its game setting are the operation's, and stay.</summary>
public sealed class UpdateCompanyTraining(CompanyTrainingDoor door, CourseDetailsChange change) : IUseCase<UpdateCompanyTrainingCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(UpdateCompanyTrainingCommand command, CancellationToken cancellationToken)
    {
        var open = await door.EnterAsync(command.CourseId, TrainingNeed.EditDetails, cancellationToken);
        if (!open.IsSuccess) return open.Error;
        var text = CourseText.Clean(command.Title, command.Description);
        if (!text.IsSuccess) return text.Error;
        return await change.RunAsync(command.CourseId,
            course => new CourseDetails(text.Value.Title, text.Value.Description, course.Status, course.GamificationEnabled, course.GameType),
            cancellationToken);
    }
}
