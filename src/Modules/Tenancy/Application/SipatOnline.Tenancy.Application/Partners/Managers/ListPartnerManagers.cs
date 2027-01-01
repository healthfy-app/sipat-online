using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Partners.Managers;

/// <summary>Who manages a partner, for the operation: the ones its list of partners counts.</summary>
public sealed class ListPartnerManagers(ICurrentActor actor, ITenantContext tenantContext, IPartnerQueries partners)
    : IUseCase<ListPartnerManagersQuery, IReadOnlyList<PartnerManagerContact>>
{
    public async Task<Result<IReadOnlyList<PartnerManagerContact>>> HandleAsync(ListPartnerManagersQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return PartnerErrors.Forbidden;
        return await partners.ManagersAsync(query.PartnerId, cancellationToken) is { } managers
            ? Result<IReadOnlyList<PartnerManagerContact>>.Success(managers)
            : PartnerErrors.PartnerNotFound;
    }
}
