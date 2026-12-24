using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders.Buyers;

/// <summary>
/// The site opens the checkout of a partner's new company with the ticket the partner's panel gave: only the partner's name
/// comes out, to say whose purchase it is. Nothing else of the partner.
/// </summary>
public sealed class GetPartnerPurchase(SiteKeys keys) : IUseCase<GetPartnerPurchaseQuery, string>
{
    public async Task<Result<string>> HandleAsync(GetPartnerPurchaseQuery query, CancellationToken cancellationToken) =>
        await keys.BoughtByAsync(query.Ticket, cancellationToken) is { } partner
            ? Result<string>.Success(partner.Name.Value)
            : Result<string>.Failure(SiteOrderErrors.PartnerInvalid);
}
