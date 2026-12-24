using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Domain.CompanyTrainings;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>The picture of a company's training, for whoever sees the training.</summary>
public sealed class GetCompanyTrainingCover(CompanyTrainingDoor door, ICourseCoverStore covers) : IUseCase<CompanyTrainingCoverQuery, PlatformCourseCover>
{
    public async Task<Result<PlatformCourseCover>> HandleAsync(CompanyTrainingCoverQuery query, CancellationToken cancellationToken)
    {
        var open = await door.EnterAsync(query.CourseId, TrainingNeed.View, cancellationToken);
        if (!open.IsSuccess) return open.Error;
        return await covers.FindAsync(query.CourseId, cancellationToken) is { } cover
            ? Result<PlatformCourseCover>.Success(cover)
            : CatalogErrors.CoverNotFound;
    }
}
