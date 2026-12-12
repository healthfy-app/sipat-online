using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The buyer asks to pay. The price is the server's, and the order is kept before the charge is made: a payment always finds
/// the order it belongs to, even if the answer never reaches the browser.
/// </summary>
public sealed class PlaceSiteOrder(ISiteOrderStore orders, ISiteOrderTickets tickets, IPaymentGateway gateway, ITenantStore tenants, TimeProvider clock)
    : IUseCase<PlaceSiteOrderCommand, SiteOrderView>
{
    /// <summary>The operation's own address: the platform answers there, never a company.</summary>
    private const string OperationKey = "ops";

    public async Task<Result<SiteOrderView>> HandleAsync(PlaceSiteOrderCommand command, CancellationToken cancellationToken)
    {
        if (!gateway.IsOn) return Result<SiteOrderView>.Failure(SiteOrderErrors.PaymentsOff);
        if (!PlanCatalog.TryParse(command.Plan, out var plan) || PlanPrices.Of(plan, command.People) is not { } price ||
            !Enum.TryParse<PaymentMethod>(command.Method, true, out var method) || !Enum.IsDefined(method))
        {
            return Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);
        }

        if (price.Value != command.Value) return Result<SiteOrderView>.Failure(SiteOrderErrors.PriceChanged);

        var buyer = Read(command);
        if (!buyer.IsSuccess) return Result<SiteOrderView>.Failure(buyer.Error);

        var key = TenantKey.Create(buyer.Value.Key);
        if (!key.IsSuccess) return Result<SiteOrderView>.Failure(key.Error);
        if (key.Value.Value == OperationKey || await tenants.FindByKeyAsync(key.Value, cancellationToken) is not null)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.KeyTaken);

        var order = new SiteOrder(Guid.CreateVersion7(), clock.GetUtcNow(), SiteOrderStatus.Pending, plan, price.Top, price.Value,
            buyer.Value with { Key = key.Value.Value }, method);
        await orders.AddAsync(order, cancellationToken);
        try
        {
            var charge = await gateway.ChargeAsync(order, cancellationToken);
            await orders.SetChargeAsync(order.Id, method, charge, cancellationToken);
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
