using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Reports;

public sealed class ListCompanyTracks(ICompanyReach companyReach, LearningActor actor, ILearningStore learningStore)
    : IUseCase<CompanyTracksQuery, IReadOnlyList<LearningTrackSummary>>
{
    public async Task<Result<IReadOnlyList<LearningTrackSummary>>> HandleAsync(CompanyTracksQuery query, CancellationToken cancellationToken)
    {
        // every day of the company, whoever it is for: only for who reaches all of it
        if (!(await companyReach.CurrentAsync(cancellationToken)).WholeCompany)
        {
            return Result<IReadOnlyList<LearningTrackSummary>>.Failure(LearningErrors.ReportForbidden);
        }

        var company = actor.Company();
        if (!company.IsSuccess)
        {
            return Result<IReadOnlyList<LearningTrackSummary>>.Failure(company.Error);
        }

        var tracks = await learningStore.ListTenantTracksAsync(company.Value, cancellationToken);
        return Result<IReadOnlyList<LearningTrackSummary>>.Success(tracks);
    }
}
