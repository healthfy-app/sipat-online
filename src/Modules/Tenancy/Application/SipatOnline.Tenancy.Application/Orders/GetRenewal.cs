using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The site opens the checkout of another SIPAT with the ticket the panel gave: the company of it, and the last buyer to start from.</summary>
public sealed class GetRenewal(SiteKeys keys, ISiteRenewalStore renewals)
    : IUseCase<GetRenewalQuery, RenewalCheckout>
{
    public async Task<Result<RenewalCheckout>> HandleAsync(GetRenewalQuery query, CancellationToken cancellationToken)
    {
        if (await keys.RenewedAsync(query.Ticket, cancellationToken) is not { } company)
            return Result<RenewalCheckout>.Failure(SiteOrderErrors.RenewalInvalid);

        var last = (await renewals.LastOfCompanyAsync(company.Id.Value, cancellationToken))?.Buyer;
        return Result<RenewalCheckout>.Success(new RenewalCheckout(company.Name.Value, company.Key.Value, last?.Cnpj, last?.Name, last?.Email));
    }
}
