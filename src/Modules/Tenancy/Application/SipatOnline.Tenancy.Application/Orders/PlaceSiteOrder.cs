using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The buyer asks to pay. The price is the server's, and the order is kept before the charge is made: a payment always finds
/// the order it belongs to, even if the answer never reaches the browser. The same request sent again finds the order it made.
/// An order to be paid with a card typed on the site is kept without a charge: its page makes one when the card comes.
/// </summary>
public sealed class PlaceSiteOrder(ISiteOrderStore orders, ISiteOrderTickets tickets, IPaymentGateway gateway, ITenantStore tenants,
    IPortalAddresses addresses, TimeProvider clock)
    : IUseCase<PlaceSiteOrderCommand, SiteOrderView>
{
    public async Task<Result<SiteOrderView>> HandleAsync(PlaceSiteOrderCommand command, CancellationToken cancellationToken)
    {
        var state = await gateway.StateAsync(cancellationToken);
        if (!state.On) return Result<SiteOrderView>.Failure(SiteOrderErrors.PaymentsOff);
        if (!PlanCatalog.TryParse(command.Plan, out var plan) || PlanPrices.Of(plan, command.People) is not { } price ||
            !Enum.TryParse<PaymentMethod>(command.Method, true, out var method))
        {
            return Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);
        }

        var typed = method == PaymentMethod.Card && state.Card is not null;
        if (!typed && !gateway.Methods.Contains(method)) return Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);

        if (price.Value != command.Value) return Result<SiteOrderView>.Failure(SiteOrderErrors.PriceChanged);

        var buyer = Read(command);
        if (!buyer.IsSuccess) return Result<SiteOrderView>.Failure(buyer.Error);

        var key = TenantKey.Create(buyer.Value.Key);
        if (!key.IsSuccess) return Result<SiteOrderView>.Failure(key.Error);

        var order = new SiteOrder(SiteOrderId.Of(command.Request), clock.GetUtcNow(), SiteOrderStatus.Pending, plan, price.Top, price.Value,
            buyer.Value with { Key = key.Value.Value }, method);
        if (await orders.FindAsync(order.Id, cancellationToken) is { } made) return await AgainAsync(made, order, typed, cancellationToken);
        if (addresses.IsOperation(key.Value.Value) || await tenants.FindByKeyAsync(key.Value, cancellationToken) is not null)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.KeyTaken);

        if (await orders.AddAsync(order, cancellationToken)) return await OpenAsync(order, typed, cancellationToken);

        // two of the same request at once: whoever comes second goes on with the order of the first, and the gateway gives both one charge
        return await orders.FindAsync(order.Id, cancellationToken) is { } first
            ? await AgainAsync(first, order, typed, cancellationToken)
            : Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);
    }

    /// <summary>
    /// The order this request already made, charged now if the gateway was away then, by the way to pay asked for now. A
    /// request that changed is not the same.
    /// </summary>
    private async Task<Result<SiteOrderView>> AgainAsync(SiteOrder made, SiteOrder asked, bool typed, CancellationToken cancellationToken)
    {
        if ((made.Plan, made.People, made.Value, made.Buyer) != (asked.Plan, asked.People, asked.Value, asked.Buyer))
            return Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);
        return made.Charge is null && made.Status == SiteOrderStatus.Pending
            ? await OpenAsync(made with { Method = asked.Method }, typed, cancellationToken)
            : Result<SiteOrderView>.Success(new SiteOrderView(tickets.Issue(made.Id), made));
    }

    /// <summary>The order with its way to pay: a charge made now, or none yet for a card, which is typed on its own page.</summary>
    private async Task<Result<SiteOrderView>> OpenAsync(SiteOrder order, bool typed, CancellationToken cancellationToken)
    {
        if (typed) return Result<SiteOrderView>.Success(new SiteOrderView(tickets.Issue(order.Id), order));
        try
        {
            var charge = await gateway.ChargeAsync(order, cancellationToken);
            // the charge is made: the order keeps it even if the buyer has left
            await orders.SetChargeAsync(order.Id, order.Method, charge, CancellationToken.None);
            return Result<SiteOrderView>.Success(new SiteOrderView(tickets.Issue(order.Id), order with { Charge = charge }));
        }
        catch (PaymentGatewayException)
        {
            return Result<SiteOrderView>.Failure(SiteOrderErrors.GatewayDown);
        }
    }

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
