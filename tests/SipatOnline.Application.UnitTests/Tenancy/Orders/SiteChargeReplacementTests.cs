using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// The charge of an order: a card page or a pix that no longer serves, another way to pay and what was paid in the
/// meantime.
/// </summary>
public sealed class SiteChargeReplacementTests : SitePurchaseScene
{
    [Fact]
    public async Task A_card_is_paid_on_the_gateways_page_and_one_being_looked_at_holds_every_other_charge()
    {
        Refused.With(await Place(Good with { Method = "card" }), "order.invalid", ErrorKind.Validation);
        gateway.Card = true;

        var view = (await Place(Good with { Method = "card" })).Value;
        Assert.Equal((PaymentMethod.Card, "pagina"), (view.Order.Method, view.Order.Charge!.PageUrl));

        gateway.Set("pay_1", PaymentState.Checking);
        Refused.With(await Change(view.Ticket, "pix"), "order.card.checking", ErrorKind.Conflict);
        Refused.With(await Change(view.Ticket, "card"), "order.card.checking", ErrorKind.Conflict);
        Assert.Single(gateway.Payments);

        // refused by the gateway, the same page goes on waiting; another way to pay takes its place
        gateway.Set("pay_1", PaymentState.Waiting);
        Assert.Equal("pay_1", (await Change(view.Ticket, "card")).Value.Order.Charge!.Id);
        Assert.Equal((PaymentMethod.Pix, "pay_2"), ((await Change(view.Ticket, "pix")).Value.Order.Method, orders.Only.Charge!.Id));
        Assert.Equal(["pay_1"], gateway.Cancelled);
    }

    [Theory]
    [InlineData(PaymentState.Ended)]
    [InlineData(PaymentState.Returned)]
    public async Task A_card_page_that_takes_no_payment_any_more_is_not_shown_and_another_one_is_made(PaymentState state)
    {
        gateway.Card = true;
        var ticket = (await Place(Good with { Method = "card" })).Value.Ticket;
        Assert.Equal("pagina", orders.Only.Charge!.PageAt(clock.GetUtcNow()));

        gateway.Set("pay_1", state);
        await Settle("pay_1");

        Assert.Equal((SiteOrderStatus.Pending, null), (orders.Only.Status, orders.Only.Charge!.PageAt(clock.GetUtcNow())));
        Assert.Equal("pay_2", (await Change(ticket, "card")).Value.Order.Charge!.Id);
    }

    [Fact]
    public async Task A_pix_that_expired_is_charged_again_and_one_still_good_is_not()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        Assert.Equal("pay_1", (await Change(ticket, "pix")).Value.Order.Charge!.Id);

        gateway.Set("pay_1", PaymentState.Ended);

        Assert.Equal("pay_2", (await Change(ticket, "pix")).Value.Order.Charge!.Id);
        Assert.Empty(gateway.Cancelled);

        // the operation changed the account: the code the buyer holds is nobody's
        gateway.Forget("pay_2");
        Assert.Equal("pay_3", (await Change(ticket, "pix")).Value.Order.Charge!.Id);
    }

    [Fact]
    public async Task Another_way_to_pay_replaces_the_charge_and_takes_the_old_one_back()
    {
        var ticket = (await Place(Good)).Value.Ticket;

        var changed = await Change(ticket, "boleto");

        Assert.Equal((PaymentMethod.Boleto, "pay_2"), (changed.Value.Order.Method, orders.Only.Charge!.Id));
        Assert.Equal("pay_1", Assert.Single(gateway.Cancelled));
    }

    [Fact]
    public async Task An_order_paid_in_the_meantime_is_settled_instead_of_charged_again()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);

        var changed = await Change(ticket, "boleto");

        Assert.Equal(SiteOrderStatus.Paid, changed.Value.Order.Status);
        Assert.Single(gateway.Payments);
        Assert.Empty(gateway.Cancelled);
    }

    [Fact]
    public async Task A_pix_paid_while_another_was_being_made_settles_the_order_and_the_new_one_is_taken_back()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        var other = orders.Only.Method == PaymentMethod.Pix ? "boleto" : "pix";
        orders.BeforeCharge = async () =>
        {
            gateway.Set("pay_1", PaymentState.Paid);
            await Settle("pay_1");
        };

        var changed = await Change(ticket, other);

        Assert.Equal((SiteOrderStatus.Paid, "pay_1"), (changed.Value.Order.Status, orders.Only.Charge!.Id));
        Assert.Equal(["pay_2"], gateway.Cancelled.Distinct());
    }

    private Task<Result<SiteOrderView>> Change(string ticket, string method) =>
        new ChangePaymentMethod(orders, tickets, gateway, Last, Next).HandleAsync(new ChangePaymentMethodCommand(ticket, method), CancellationToken.None);
}
