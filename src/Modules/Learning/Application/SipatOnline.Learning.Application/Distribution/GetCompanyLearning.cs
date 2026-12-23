using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The published trainings of a company and the courses it already has, for the operation to hand it another.</summary>
public sealed class GetCompanyLearning(CompanyLearningAccess companies) : IUseCase<CompanyLearningQuery, CompanyLearningCatalog>
{
    public Task<Result<CompanyLearningCatalog>> HandleAsync(CompanyLearningQuery query, CancellationToken cancellationToken) =>
        companies.GetAsync(query.CompanyId, cancellationToken);
}
