using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Reach;

/// <summary>The operation's door to one company's learning.</summary>
public sealed class CompanyLearningAccess(ICompanyDirectory companies, ICurrentActor actor, ITenantContext context)
{
    /// <summary>Why whoever asks may not act on this company's learning, or null.</summary>
    public async Task<DomainError?> RefuseAsync(Guid companyId, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, context)) return LearningErrors.OperationOnly;
        return await companies.IsActiveAsync(companyId, cancellationToken) ? null : LearningErrors.CompanyNotFound;
    }
}
