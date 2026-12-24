using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.CompanyTrainings;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>Takes the picture off a company's training.</summary>
public sealed class RemoveCompanyTrainingCover(CompanyTrainingDoor door, IUseCase<RemoveCourseCoverCommand, PlatformCourse> remove)
    : IUseCase<RemoveCompanyTrainingCoverCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(RemoveCompanyTrainingCoverCommand command, CancellationToken cancellationToken)
    {
        var open = await door.EnterAsync(command.CourseId, TrainingNeed.EditDetails, cancellationToken);
        if (!open.IsSuccess) return open.Error;
        return await remove.HandleAsync(new RemoveCourseCoverCommand(command.CourseId), cancellationToken);
    }
}
