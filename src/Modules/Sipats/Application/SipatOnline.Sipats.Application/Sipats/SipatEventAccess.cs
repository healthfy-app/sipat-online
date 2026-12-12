using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>The checks every training use case starts with: whoever asks manages trainings, in which company, and who they are.</summary>
public sealed class SipatEventAccess(ICompanyReach companyReach, ITenantContext tenantContext, ICurrentActor actor)
{
    /// <summary>An administrator manages every training of the company; a coordinator, the ones of their units.</summary>
    public async Task<Result<bool>> ManagesAsync(CancellationToken cancellationToken) =>
        (await companyReach.CurrentAsync(cancellationToken)).Manages
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(SipatsErrors.Forbidden);

    /// <summary>
    /// The company of the request. Without one the company filter is off and the store would read every company's trainings,
    /// so no use case touches the store before this answers.
    /// </summary>
    public Result<TenantId> Company() =>
        tenantContext.CurrentTenantId is { IsEmpty: false } company
            ? Result<TenantId>.Success(company)
            : Result<TenantId>.Failure(SipatsErrors.CompanyRequired);

    /// <summary>Who signs the record in the audit.</summary>
    public Result<string> Actor() =>
        !string.IsNullOrWhiteSpace(actor.UserId)
            ? Result<string>.Success(actor.UserId)
            : Result<string>.Failure(SipatsErrors.ActorRequired);
}
