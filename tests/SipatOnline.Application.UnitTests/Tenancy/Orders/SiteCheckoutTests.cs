using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// The order made at the checkout: the price of the server, what is refused before any charge and the same request
/// sent again.
/// </summary>
public sealed class SiteCheckoutTests : SitePurchaseScene
{
    [Fact]
    public async Task The_order_is_the_bracket_at_the_servers_price_with_the_data_cleaned()
    {
        var view = (await Place(Good)).Value;

        var order = orders.Only;
        Assert.Equal((CompanyPlan.Ouro, 150, 1472m, SiteOrderStatus.Pending), (order.Plan, order.People, order.Value, order.Status));
        Assert.Equal(new SiteBuyer("11222333000181", "Boa Safra", "boa-safra", "Ana Lima", "ana@boasafra.com.br", "11988887777"), order.Buyer);
        Assert.Equal(("pay_1", "codigo"), (order.Charge!.Id, order.Charge.PixCode));
        Assert.Equal(tickets.Issue(order.Id), view.Ticket);
    }

    [Fact]
    public async Task A_value_that_is_not_the_servers_is_refused_before_any_charge()
    {
        Refused.With(await Place(Good with { Value = 1 }), "order.price.changed", ErrorKind.Conflict);
        Assert.Equal((0, 0), (orders.Count, gateway.Payments.Count));
    }

    [Theory]
    [InlineData("ops", "tenant.key.invalid", ErrorKind.Validation)]
    [InlineData("OPS", "tenant.key.invalid", ErrorKind.Validation)]
    [InlineData("donima", "order.key.taken", ErrorKind.Conflict)]
    public async Task An_address_in_use_or_of_the_platform_is_refused_before_any_charge(string key, string code, ErrorKind kind)
    {
        tenants.Tenants.Add(SipatOnline.Tenancy.Domain.Tenants.Tenant.Create("donima", "Dônima", CompanyScene.Now).Value);

        Refused.With(await Place(Good with { Key = key }), code, kind);
        Assert.Empty(gateway.Payments);
    }

    [Fact]
    public async Task What_cannot_be_sold_is_refused()
    {
        Refused.With(await Place(Good with { Plan = "Platina" }), "order.invalid", ErrorKind.Validation);
        Refused.With(await Place(Good with { People = 2001 }), "order.invalid", ErrorKind.Validation);
        Refused.With(await Place(Good with { Method = "7" }), "order.invalid", ErrorKind.Validation);
        Refused.With(await Place(Good with { Cnpj = "11.222.333/0001-82" }), "order.buyer.invalid", ErrorKind.Validation);
        Refused.With(await Place(Good with { Company = "Boa\nSafra" }), "order.buyer.invalid", ErrorKind.Validation);
        gateway.IsOn = false;
        Refused.With(await Place(Good), "order.payments.off", ErrorKind.Unavailable);
    }

    [Fact]
    public async Task A_gateway_that_is_away_leaves_the_order_waiting_and_says_so()
    {
        gateway.Down = true;

        Refused.With(await Place(Good), "order.gateway.down", ErrorKind.Unavailable);
        Assert.Null(orders.Only.Charge);
    }

    [Fact]
    public async Task The_same_request_sent_again_is_the_same_order_and_the_same_charge()
    {
        var request = Good with { Request = Guid.NewGuid() };
        gateway.Down = true;
        Refused.With(await Place(request), "order.gateway.down", ErrorKind.Unavailable);
        gateway.Down = false;

        var first = (await Place(request)).Value;
        var second = (await Place(request)).Value;

        Assert.Equal((1, 1), (orders.Count, gateway.Payments.Count));
        Assert.Equal((first.Ticket, "pay_1"), (second.Ticket, second.Order.Charge!.Id));
        // the id of the request is the buyer's secret: whoever changes what was bought does not get the order back
        Refused.With(await Place(request with { Email = "outra@boasafra.com.br" }), "order.invalid", ErrorKind.Validation);
    }
}
