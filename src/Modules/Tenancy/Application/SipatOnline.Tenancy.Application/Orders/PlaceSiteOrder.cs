using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Contacts;
using SipatOnline.Tenancy.Domain.Orders;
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
        if (!state.On) return SiteOrderErrors.PaymentsOff;
        var purchase = await PurchaseAsync(command, cancellationToken);
        if (!purchase.IsSuccess) return purchase.Error;
        var asked = Read(purchase.Value, state);
        if (!asked.IsSuccess) return asked.Error;

        var (order, key) = asked.Value;
        if (await orders.FindAsync(order.Id, cancellationToken) is { } made) return await AgainAsync(made, order, command.Address, cancellationToken);
        if (!order.IsRenewal && await keys.IsTakenAsync(key, cancellationToken)) return SiteOrderErrors.KeyTaken;
        if (await orders.AddAsync(order, cancellationToken)) return await OpenAsync(order, command.Address, cancellationToken);

        // two of the same request at once: whoever comes second goes on with the order of the first, and the gateway gives both one charge
        return await orders.FindAsync(order.Id, cancellationToken) is { } first
            ? await AgainAsync(first, order, command.Address, cancellationToken)
            : SiteOrderErrors.Invalid;
    }

    /// <summary>What the ticket that came with the request makes of it: another SIPAT of a company, a new company of a partner or, without one, the site's own sale.</summary>
    private async Task<Result<Purchase>> PurchaseAsync(PlaceSiteOrderCommand command, CancellationToken cancellationToken)
    {
        if (command.RenewalTicket is not null)
        {
            if (await keys.RenewedAsync(command.RenewalTicket, cancellationToken) is not ({ } company, _)) return SiteOrderErrors.RenewalInvalid;
            // a company of a partner is charged at the partner's table, the one its checkout showed
            return Result<Purchase>.Success(new Purchase(command with { Company = company.Name.Value, Key = company.Key.Value },
                IsResale: company.PartnerId is not null, Renews: company.Id.Value));
        }

        if (command.PartnerTicket is null) return Result<Purchase>.Success(new Purchase(command, IsResale: false));
        if (await keys.BoughtByAsync(command.PartnerTicket, cancellationToken) is not { } seller) return SiteOrderErrors.PartnerInvalid;
        // a new company bought from a partner's panel: it is the partner's from the start, at the partner's table
        return Result<Purchase>.Success(new Purchase(command, IsResale: true, Partner: seller.Id.Value));
    }

    /// <summary>The order that was asked for, at the price of the server, and the address its company will have.</summary>
    private Result<(SiteOrder Order, TenantKey Key)> Read(Purchase purchase, PaymentsState state)
    {
        var command = purchase.Asked;
        if (!PlanCatalog.TryParse(command.Plan, out var plan) || PlanPrices.Of(plan, command.People, purchase.IsResale) is not { } price ||
            Choice.Of<PaymentMethod>(command.Method) is not { } method || !state.Takes(method))
        {
            return SiteOrderErrors.Invalid;
        }

        if (price.Value != command.Value) return SiteOrderErrors.PriceChanged;
        var buyer = ReadBuyer(command);
        if (!buyer.IsSuccess) return buyer.Error;
        var key = TenantKey.Create(buyer.Value.Key);
        if (!key.IsSuccess) return key.Error;

        var order = new SiteOrder(SiteOrderId.Of(command.Request), clock.GetUtcNow(), SiteOrderStatus.Pending, plan, price.Top, price.Value,
            buyer.Value with { Key = key.Value.Value }, method, CompanyId: purchase.Renews, RenewsCompanyId: purchase.Renews, PartnerId: purchase.Partner);
        return Result<(SiteOrder, TenantKey)>.Success((order, key.Value));
    }

    /// <summary>
    /// The order this request already made, charged now if the gateway was away then, by the way to pay asked for now. A
    /// request that changed is not the same.
    /// </summary>
    private async Task<Result<SiteOrderView>> AgainAsync(SiteOrder made, SiteOrder asked, string? address, CancellationToken cancellationToken)
    {
        if ((made.Plan, made.People, made.Value, made.Buyer, made.RenewsCompanyId, made.PartnerId) !=
            (asked.Plan, asked.People, asked.Value, asked.Buyer, asked.RenewsCompanyId, asked.PartnerId))
            return SiteOrderErrors.Invalid;
        return made.Charge is null && made.Status == SiteOrderStatus.Pending
            ? await OpenAsync(made with { Method = asked.Method }, address, cancellationToken)
            : Result<SiteOrderView>.Success(new SiteOrderView(tickets.Issue(made.Id), made));
    }

    private Task<Result<SiteOrderView>> OpenAsync(SiteOrder order, string? address, CancellationToken cancellationToken) =>
        next.MakeAsync(tickets.Issue(order.Id), order, order.Method, address, cancellationToken);

    private static Result<SiteBuyer> ReadBuyer(PlaceSiteOrderCommand command)
    {
        var company = TenantName.Create(command.Company);
        if (!company.IsSuccess) return company.Error;
        if (Cnpj.Normalize(command.Cnpj) is not { } cnpj || ContactRules.Phone(command.Phone) is not { } phone ||
            ContactRules.Name(command.Name) is not { } name || ContactRules.Email(command.Email) is not { } email ||
            name.Any(char.IsControl) || company.Value.Value.Any(char.IsControl))
        {
            return SiteOrderErrors.BuyerInvalid;
        }

        return Result<SiteBuyer>.Success(new SiteBuyer(cnpj, company.Value.Value, command.Key ?? string.Empty, name, email, phone));
    }

    /// <summary>What is being bought: the request, with the company's own name and address when it renews (<paramref name="Renews"/>), and whose table prices it.</summary>
    private sealed record Purchase(PlaceSiteOrderCommand Asked, bool IsResale, Guid? Renews = null, Guid? Partner = null);
}
