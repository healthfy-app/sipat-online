using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders.Renewals;

/// <summary>
/// The site opens the checkout of another SIPAT with the ticket the panel gave: the company of it, and the last buyer to start
/// from; a company that never bought on the site starts from who asked for the ticket, with no CNPJ.
/// </summary>
public sealed class GetRenewal(SiteKeys keys, ISiteRenewalStore renewals)
    : IUseCase<GetRenewalQuery, RenewalCheckout>
{
    public async Task<Result<RenewalCheckout>> HandleAsync(GetRenewalQuery query, CancellationToken cancellationToken)
    {
        if (await keys.RenewedAsync(query.Ticket, cancellationToken) is not ({ } company, { } ticket))
            return Result<RenewalCheckout>.Failure(SiteOrderErrors.RenewalInvalid);

        var (name, key) = (company.Name.Value, company.Key.Value);
        // a company of a partner is bought at the partner's table
        var resale = company.PartnerId is not null;
        return (await renewals.LastOfCompanyAsync(company.Id.Value, cancellationToken))?.Buyer is { } last
            ? Result<RenewalCheckout>.Success(new RenewalCheckout(name, key, last.Cnpj, last.Name, last.Email, resale))
            : Result<RenewalCheckout>.Success(new RenewalCheckout(name, key, null, ticket.Name, ticket.Email, resale));
    }
}
