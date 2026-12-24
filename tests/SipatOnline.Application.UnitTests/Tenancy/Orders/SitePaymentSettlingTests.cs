using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// A payment counts only when the gateway confirms it for the whole order, once, and money given back closes it.
/// </summary>
public sealed class SitePaymentSettlingTests : SitePurchaseScene
{
    [Fact]
    public async Task A_payment_counts_once_and_only_when_the_gateway_says_so()
    {
        await Place(Good);

        Assert.True((await Settle("pay_1")).Value);
        Assert.Equal(SiteOrderStatus.Pending, orders.Only.Status);

        gateway.Set("pay_1", PaymentState.Paid);
        Assert.True((await Settle("pay_1")).Value);
        Assert.True((await Settle("pay_1")).Value);
        Assert.Equal((SiteOrderStatus.Paid, (DateTimeOffset?)CompanyScene.Now), (orders.Only.Status, orders.Only.PaidAt));
    }

    [Fact]
    public async Task A_payment_of_less_than_the_order_or_of_something_else_opens_nothing()
    {
        await Place(Good);

        gateway.Set("pay_1", PaymentState.Paid, value: 1471.99m);
        await Settle("pay_1");
        Assert.Equal(SiteOrderStatus.Pending, orders.Only.Status);

        gateway.Set("pay_1", PaymentState.Paid, value: 1472m, orderId: Guid.NewGuid());
        Assert.False((await Settle("pay_1")).Value);
        Assert.False((await Settle("pay_99")).Value);
        Assert.Equal(SiteOrderStatus.Pending, orders.Only.Status);
    }

    [Fact]
    public async Task A_notice_the_gateway_cannot_confirm_is_refused_so_that_it_comes_again()
    {
        await Place(Good);
        gateway.Down = true;

        Refused.With(await Settle("pay_1"), "order.gateway.down", ErrorKind.Unavailable);
    }

    [Fact]
    public async Task Money_given_back_closes_the_order()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);
        await Settle("pay_1");
        gateway.Set("pay_1", PaymentState.Returned);
        await Settle("pay_1");

        Assert.Equal(SiteOrderStatus.Refunded, orders.Only.Status);
        Refused.With(await Activate(ticket), "order.already_used", ErrorKind.Conflict);
    }

    [Fact]
    public async Task The_buyer_s_check_reads_the_payment_the_notice_did_not_bring()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);

        Assert.Equal(SiteOrderStatus.Pending, (await Find(ticket, check: false)).Value.Order.Status);
        Assert.Equal(SiteOrderStatus.Paid, (await Find(ticket, check: true)).Value.Order.Status);
    }

    private Task<Result<SiteOrderView>> Find(string ticket, bool check) =>
        new GetSiteOrder(orders, tickets, Last).HandleAsync(new GetSiteOrderQuery(ticket, check), CancellationToken.None);
}
