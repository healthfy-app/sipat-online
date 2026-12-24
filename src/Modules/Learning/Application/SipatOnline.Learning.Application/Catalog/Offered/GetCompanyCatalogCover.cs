using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Application.CompanyTrainings;

namespace SipatOnline.Learning.Application.Catalog.Offered;

/// <summary>
/// The picture of a training for a company choosing from the catalog. The content of a training is its company's, and in it
/// of who sees that training; the rest is the operation's library.
/// </summary>
public sealed class GetCompanyCatalogCover(CatalogAccess access, ICompanyTrainings trainings, ICourseCoverStore covers)
    : IUseCase<CompanyCatalogCoverQuery, PlatformCourseCover>
{
    public async Task<Result<PlatformCourseCover>> HandleAsync(CompanyCatalogCoverQuery query, CancellationToken cancellationToken) =>
        await SeesAsync(query.CourseId, cancellationToken) && await covers.FindAsync(query.CourseId, cancellationToken) is { } cover
            ? Result<PlatformCourseCover>.Success(cover)
            : CatalogErrors.CoverNotFound;

    private async Task<bool> SeesAsync(Guid courseId, CancellationToken cancellationToken) =>
        !await trainings.IsContentAsync(courseId, cancellationToken) ||
        (access.CurrentCompanyId is { } company && await trainings.OfCourseAsync(company, courseId, cancellationToken) is not null);
}
