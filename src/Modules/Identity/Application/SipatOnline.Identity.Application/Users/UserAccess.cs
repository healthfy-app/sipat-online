using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Who is asking, in which company, and how far they reach in it.</summary>
public sealed class UserAccess(ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach)
{
    /// <summary>The account of whoever asks, when they have one.</summary>
    public Guid? Me => Guid.TryParse(actor.UserId, out var id) ? id : null;

    public ValueTask<CompanyReach> ReachAsync(CancellationToken cancellationToken) => companyReach.CurrentAsync(cancellationToken);

    /// <summary>The company of the request. Without one the company filter is off, so nothing is read before this answers.</summary>
    public Result<TenantId> Company() =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenant
            ? Result<TenantId>.Success(tenant)
            : Result<TenantId>.Failure(IdentityErrors.CompanyRequired);

    /// <summary>Whoever is asking, for the history: a change nobody can be named for is not made.</summary>
    public Result<string> Actor() =>
        string.IsNullOrWhiteSpace(actor.UserId)
            ? Result<string>.Failure(IdentityErrors.ActorRequired)
            : Result<string>.Success(actor.UserId);
}
