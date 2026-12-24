using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>The checks every training use case starts with: whoever asks manages trainings, and in which company.</summary>
public sealed class SipatEventAccess(ICompanyReach companyReach, ITenantContext tenantContext)
{
    /// <summary>An administrator manages every training of the company; a coordinator, the ones of their units.</summary>
    public async Task<Result<Done>> ManagesAsync(CancellationToken cancellationToken) =>
        (await companyReach.CurrentAsync(cancellationToken)).Manages
            ? Done.Success
            : SipatsErrors.Forbidden;

    /// <summary>
    /// The company of the request. Without one the company filter is off and the store would read every company's trainings,
    /// so no use case touches the store before this answers.
    /// </summary>
    public Result<TenantId> Company() =>
        tenantContext.CurrentTenantId is { IsEmpty: false } company
            ? Result<TenantId>.Success(company)
            : Result<TenantId>.Failure(SipatsErrors.CompanyRequired);
}
