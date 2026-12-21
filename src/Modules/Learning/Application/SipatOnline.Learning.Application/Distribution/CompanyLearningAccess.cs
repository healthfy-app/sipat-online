using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The operation's door to one company's learning: who may pass, and what the company has published.</summary>
public sealed class CompanyLearningAccess(ICompanyLearningReads reads, ICurrentActor actor, ITenantContext context)
{
    private bool Authorized => actor.IsInRole(PlatformRoles.PlatformOperator) && context.CurrentTenantId is null;

    public async Task<Result<CompanyLearningCatalog>> GetAsync(Guid tenantId, CancellationToken token)
    {
        if (!Authorized) return DistributionErrors.Failure<CompanyLearningCatalog>("learning.forbidden", "Acesso restrito à operação.");
        if (!await reads.ActiveAsync(tenantId, token))
            return DistributionErrors.Failure<CompanyLearningCatalog>("learning.company_not_found", "Empresa não encontrada.");
        var events = await reads.PublishedEventsAsync(tenantId, token);
        var courses = await reads.CoursesAsync(tenantId, token);
        return Result<CompanyLearningCatalog>.Success(new(events, courses));
    }
}
