using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>How many people an audience reaches, before it is saved.</summary>
public sealed class CountTrainingAudience(ITenantContext tenant, AudienceFinding finding) : IUseCase<AudienceCountQuery, AudienceCount>
{
    public async Task<Result<AudienceCount>> HandleAsync(AudienceCountQuery query, CancellationToken cancellationToken)
    {
        var company = tenant.Company();
        if (!company.IsSuccess) return company.Error;
        return Result<AudienceCount>.Success((await finding.InAsync(company.Value.Value, query.Targets, cancellationToken)).Count);
    }
}
