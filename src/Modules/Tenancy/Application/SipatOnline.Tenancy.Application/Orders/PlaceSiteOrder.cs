using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Quotes;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The buyer asks to pay. The price is the server's, and the order is kept before the charge is made: a payment always finds
/// the order it belongs to, even if the answer never reaches the browser. The same request sent again finds the order it made.
/// With a renewal ticket it is another SIPAT of the company of the ticket: its name and address are the company's, whatever
/// the page sent, and the address being in use is the point.
/// </summary>
public sealed class PlaceSiteOrder(ISiteOrderStore orders, ISiteOrderTickets tickets, IPaymentGateway gateway, SiteKeys keys,
    NextCharge next, TimeProvider clock)
    : IUseCase<PlaceSiteOrderCommand, SiteOrderView>
{
    public async Task<Result<SiteOrderView>> HandleAsync(PlaceSiteOrderCommand command, CancellationToken cancellationToken)
    {
        var state = await gateway.StateAsync(cancellationToken);
        if (!state.On) return Result<SiteOrderView>.Failure(SiteOrderErrors.PaymentsOff);
        Guid? renews = null;
        var resale = false;
        if (command.RenewalTicket is not null)
        {
            if (await keys.RenewedAsync(command.RenewalTicket, cancellationToken) is not ({ } company, _))
                return Result<SiteOrderView>.Failure(SiteOrderErrors.RenewalInvalid);
            renews = company.Id.Value;
            // a company of a partner is charged at the partner's table, the one its checkout showed
            resale = company.PartnerId is not null;
            command = command with { Company = company.Name.Value, Key = company.Key.Value };
        }

        // a new company bought from a partner's panel: it is the partner's from the start, at the partner's table
        Guid? partner = null;
        if (renews is null && command.PartnerTicket is not null)
        {
            if (await keys.BoughtByAsync(command.PartnerTicket, cancellationToken) is not { } seller)
                return Result<SiteOrderView>.Failure(SiteOrderErrors.PartnerInvalid);
            partner = seller.Id.Value;
            resale = true;
        }

        if (!PlanCatalog.TryParse(command.Plan, out var plan) || PlanPrices.Of(plan, command.People, resale) is not { } price ||
            !Enum.TryParse<PaymentMethod>(command.Method, true, out var method) || !state.Takes(method))
        {
            return Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);
        }

        if (price.Value != command.Value) return Result<SiteOrderView>.Failure(SiteOrderErrors.PriceChanged);

        var buyer = Read(command);
        if (!buyer.IsSuccess) return Result<SiteOrderView>.Failure(buyer.Error);

        var key = TenantKey.Create(buyer.Value.Key);
        if (!key.IsSuccess) return Result<SiteOrderView>.Failure(key.Error);

        var order = new SiteOrder(SiteOrderId.Of(command.Request), clock.GetUtcNow(), SiteOrderStatus.Pending, plan, price.Top, price.Value,
            buyer.Value with { Key = key.Value.Value }, method, CompanyId: renews, RenewsCompanyId: renews,
            PartnerId: partner);
        if (await orders.FindAsync(order.Id, cancellationToken) is { } made) return await AgainAsync(made, order, command.Address, cancellationToken);
        if (renews is null && await keys.IsTakenAsync(key.Value, cancellationToken)) return Result<SiteOrderView>.Failure(SiteOrderErrors.KeyTaken);

        if (await orders.AddAsync(order, cancellationToken)) return await OpenAsync(order, command.Address, cancellationToken);

        // two of the same request at once: whoever comes second goes on with the order of the first, and the gateway gives both one charge
        return await orders.FindAsync(order.Id, cancellationToken) is { } first
            ? await AgainAsync(first, order, command.Address, cancellationToken)
            : Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);
    }

    /// <summary>
    /// The order this request already made, charged now if the gateway was away then, by the way to pay asked for now. A
    /// request that changed is not the same.
    /// </summary>
    private async Task<Result<SiteOrderView>> AgainAsync(SiteOrder made, SiteOrder asked, string? address, CancellationToken cancellationToken)
    {
        if ((made.Plan, made.People, made.Value, made.Buyer, made.RenewsCompanyId, made.PartnerId) !=
            (asked.Plan, asked.People, asked.Value, asked.Buyer, asked.RenewsCompanyId, asked.PartnerId))
            return Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);
        return made.Charge is null && made.Status == SiteOrderStatus.Pending
            ? await OpenAsync(made with { Method = asked.Method }, address, cancellationToken)
            : Result<SiteOrderView>.Success(new SiteOrderView(tickets.Issue(made.Id), made));
    }

    private Task<Result<SiteOrderView>> OpenAsync(SiteOrder order, string? address, CancellationToken cancellationToken) =>
        next.MakeAsync(tickets.Issue(order.Id), order, order.Method, address, cancellationToken);

    private static Result<SiteBuyer> Read(PlaceSiteOrderCommand command)
    {
        var company = TenantName.Create(command.Company);
        if (!company.IsSuccess) return Result<SiteBuyer>.Failure(company.Error);
        var name = QuoteRequestRules.Optional(command.Name);
        var email = QuoteRequestRules.Optional(command.Email)?.ToLowerInvariant();
        if (SiteOrderRules.Cnpj(command.Cnpj) is not { } cnpj || SiteOrderRules.Phone(command.Phone) is not { } phone ||
            name is null || name.Length > QuoteRequestRules.NameLength || name.Any(char.IsControl) || company.Value.Value.Any(char.IsControl) || email is null || !QuoteRequestRules.IsEmail(email))
        {
            return Result<SiteBuyer>.Failure(SiteOrderErrors.BuyerInvalid);
        }

        return Result<SiteBuyer>.Success(new SiteBuyer(cnpj, company.Value.Value, command.Key ?? string.Empty, name, email, phone));
    }
}
