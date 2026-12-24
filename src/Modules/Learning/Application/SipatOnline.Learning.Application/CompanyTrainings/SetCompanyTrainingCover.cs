using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.CompanyTrainings;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>Gives a company's training its picture.</summary>
public sealed class SetCompanyTrainingCover(CompanyTrainingDoor door, IUseCase<SetCourseCoverCommand, PlatformCourse> set)
    : IUseCase<SetCompanyTrainingCoverCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(SetCompanyTrainingCoverCommand command, CancellationToken cancellationToken)
    {
        var open = await door.EnterAsync(command.CourseId, TrainingNeed.EditDetails, cancellationToken);
        if (!open.IsSuccess) return open.Error;
        return await set.HandleAsync(new SetCourseCoverCommand(command.CourseId, command.File), cancellationToken);
    }
}
