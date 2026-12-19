using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>Every partner, for the operation.</summary>
public sealed class ListPartners(ICurrentActor actor, ITenantContext tenantContext, IPartnerQueries partners)
    : IUseCase<ListPartnersQuery, IReadOnlyList<PartnerOverview>>
{
    public async Task<Result<IReadOnlyList<PartnerOverview>>> HandleAsync(ListPartnersQuery query, CancellationToken cancellationToken) =>
        PlatformOperation.IsAsking(actor, tenantContext)
            ? Result<IReadOnlyList<PartnerOverview>>.Success(await partners.ListAsync(cancellationToken))
            : Result<IReadOnlyList<PartnerOverview>>.Failure(PartnerErrors.Forbidden);
}
