using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Entries;

/// <summary>The operation's two decisions on a company that did not wait for the payment, each apart from the other.</summary>
public sealed class EntryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_sees_and_decides(bool operatorInsideTheCompany)
    {
        var scene = operatorInsideTheCompany
            ? await BoletoScene.WaitingAsync(FakeCurrentActor.Operator, CompanyScene.CompanyId)
            : await BoletoScene.WaitingAsync(FakeCurrentActor.Administrator);

        Refused.With(await scene.ListAsync(), "entry.forbidden", ErrorKind.Forbidden);
        Refused.With(await scene.CountAsync(), "entry.forbidden", ErrorKind.Forbidden);
        Refused.With(await scene.MoveAsync("Allowed"), "entry.forbidden", ErrorKind.Forbidden);
        Refused.With(await scene.SayAsync("Paid"), "entry.forbidden", ErrorKind.Forbidden);
        Assert.Empty(scene.Journal);
        Assert.Equal((EntryStatus.Waiting, OrderPaymentStatus.Pending), (scene.Order.Entry, scene.Order.Payment));
    }

    [Fact]
    public async Task Letting_a_company_in_opens_its_portal_and_leaves_the_payment_pending()
    {
        var scene = await BoletoScene.WaitingAsync();
        Assert.Equal(1, (await scene.CountAsync()).Value);

        var line = (await scene.MoveAsync("Allowed")).Value;

        Assert.Equal((EntryStatus.Allowed, OrderPaymentStatus.Pending, (DateTimeOffset?)scene.Clock.Now), (line.Order.Entry, line.Order.Payment, line.Order.EntryAt));
        Assert.True(scene.Companies.Saved!.IsActive);
        Assert.Equal(["begin", "settings", "audit:tenant.reactivated", "settings", "audit:tenant.access_until", "mail:PortalOpened", "audit:order.entry.allowed", "commit"],
            scene.Journal);
        Assert.Equal(("operator-1", scene.Order.Id.ToString("D")), (scene.Audit.Records[^1].ActorId, scene.Audit.Records[^1].SubjectId));
        // the company is no longer at the door, but its line stays: it still owes the boleto
        Assert.Equal((0, 1), ((await scene.CountAsync()).Value, (await scene.ListAsync()).Value.Lines.Items.Count));
    }

    [Fact]
    public async Task The_entry_goes_back_and_forth_as_the_operation_wants_and_the_company_follows()
    {
        var scene = await BoletoScene.WaitingAsync();

        await scene.MoveAsync("Allowed");
        Assert.Equal(EntryStatus.Blocked, (await scene.MoveAsync("Blocked")).Value.Order.Entry);
        Assert.False(scene.Companies.Saved!.IsActive);
        Assert.Equal(EntryStatus.Allowed, (await scene.MoveAsync("Allowed")).Value.Order.Entry);
        Assert.True(scene.Companies.Saved.IsActive);
        Assert.Equal(EntryStatus.Waiting, (await scene.MoveAsync("Waiting")).Value.Order.Entry);
        Assert.False(scene.Companies.Saved.IsActive);
        Assert.Equal(OrderPaymentStatus.Pending, scene.Order.Payment);
    }

    [Fact]
    public async Task Asking_for_what_already_is_changes_nothing_and_records_nothing()
    {
        var scene = await BoletoScene.WaitingAsync();

        Assert.True((await scene.MoveAsync("Waiting")).IsSuccess);
        Assert.True((await scene.SayAsync("Pending")).IsSuccess);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task What_is_not_an_entry_or_a_payment_is_refused()
    {
        var scene = await BoletoScene.WaitingAsync();

        foreach (var entry in new[] { "None", "7", "Aberta", "" })
            Refused.With(await scene.MoveAsync(entry), "entry.invalid", ErrorKind.Validation);
        foreach (var payment in new[] { "Vencido", "9", "" })
            Refused.With(await scene.SayAsync(payment), "entry.invalid", ErrorKind.Validation);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task An_order_that_never_asked_to_come_in_is_not_on_the_screen()
    {
        var scene = new BoletoScene();
        await scene.PlaceAsync(BoletoScene.Good with { Method = "pix" });

        Assert.Empty((await scene.ListAsync()).Value.Lines.Items);
        Refused.With(await scene.MoveAsync("Allowed"), "entry.not_found", ErrorKind.NotFound);
        Refused.With(await scene.SayAsync("Paid"), "entry.not_found", ErrorKind.NotFound);
    }

    [Fact]
    public async Task Two_operators_at_the_same_order_do_not_undo_each_other_without_knowing()
    {
        var scene = await BoletoScene.WaitingAsync();
        scene.Entries.Meanwhile = async () => await scene.Orders.Change(scene.Order.Id, order => order with { Entry = EntryStatus.Blocked });
        Refused.With(await scene.MoveAsync("Allowed"), "entry.moved", ErrorKind.Conflict);
        Assert.Equal(EntryStatus.Blocked, scene.Order.Entry);

        scene.Entries.Meanwhile = async () => await scene.Orders.Change(scene.Order.Id, order => order with { Status = SiteOrderStatus.Active });
        Refused.With(await scene.SayAsync("Paid"), "entry.moved", ErrorKind.Conflict);
    }

    [Fact]
    public async Task Said_to_be_paid_the_order_is_worth_as_one_the_gateway_confirmed()
    {
        var scene = await BoletoScene.WaitingAsync();

        var line = (await scene.SayAsync("Paid")).Value;

        Assert.Equal((SiteOrderStatus.Active, true, (DateTimeOffset?)scene.Clock.Now), (line.Order.Status, line.Order.PaidByHand, line.Order.PaidAt));
        // the one who paid comes in, as with any payment
        Assert.Equal(EntryStatus.Allowed, line.Order.Entry);
        Assert.Equal([SiteMailKind.OrderPaid, SiteMailKind.OrderSold], scene.Mails.Rows.TakeLast(2).Select(row => row.Kind));
        Assert.Equal("audit:order.payment.paid", scene.Journal[^2]);
    }

    [Fact]
    public async Task The_gateway_s_word_takes_the_place_of_the_operation_s_and_the_sale_keeps_its_day()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.SayAsync("Paid");
        var day = scene.Clock.Now;
        scene.Clock.Now = day.AddDays(3);

        await scene.BankPaysAsync();

        Assert.Equal((SiteOrderStatus.Active, false, (DateTimeOffset?)day), (scene.Order.Status, scene.Order.PaidByHand, scene.Order.PaidAt));
        Refused.With(await scene.SayAsync("Pending"), "entry.payment.confirmed", ErrorKind.Conflict);
        Assert.Equal(OrderPaymentStatus.Refunded, (await scene.SayAsync("Refunded")).Value.Order.Payment);
    }

    [Fact]
    public async Task What_was_said_by_hand_can_be_unsaid_and_the_door_stays_as_it_is()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.SayAsync("Paid");

        var line = (await scene.SayAsync("Pending")).Value;

        Assert.Equal((SiteOrderStatus.Pending, EntryStatus.Allowed, false, (DateTimeOffset?)null),
            (line.Order.Status, line.Order.Entry, line.Order.PaidByHand, line.Order.PaidAt));
        Assert.True(scene.Companies.Saved!.IsActive);
        Refused.With(await scene.SayAsync("Refunded"), "entry.payment.never_paid", ErrorKind.Conflict);

        // it is still the boleto it was: the bank's word settles it
        await scene.BankPaysAsync();
        Assert.Equal((SiteOrderStatus.Active, false), (scene.Order.Status, scene.Order.PaidByHand));
    }

    [Fact]
    public async Task What_the_bank_confirms_meanwhile_is_not_unsaid()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.SayAsync("Paid");
        scene.Entries.Meanwhile = async () => await scene.BankPaysAsync();

        Refused.With(await scene.SayAsync("Pending"), "entry.moved", ErrorKind.Conflict);
        Assert.Equal((OrderPaymentStatus.Paid, false), (scene.Order.Payment, scene.Order.PaidByHand));
    }

    [Fact]
    public async Task A_boleto_paid_after_the_money_was_given_back_by_hand_is_told_to_the_operation()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.SayAsync("Paid");
        await scene.SayAsync("Refunded");
        var boleto = scene.Order.Charge!.Id;

        await scene.BankPaysAsync();

        Assert.Equal([boleto], scene.Alarm.Raised);
        Assert.Equal(OrderPaymentStatus.Refunded, scene.Order.Payment);
    }

    [Fact]
    public async Task A_charge_the_bank_gave_back_does_not_undo_what_the_operation_marked_as_paid_and_it_is_told()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.SayAsync("Paid");
        var charge = scene.Order.Charge!.Id;
        scene.Gateway.Set(charge, PaymentState.Returned);

        await scene.SettleAsync();
        Assert.Equal((SiteOrderStatus.Active, true), (scene.Order.Status, scene.Order.PaidByHand));
        Assert.Equal([charge], scene.Alarm.Raised);

        // once the operation says the money went back there is nothing left to tell
        await scene.SayAsync("Refunded");
        await scene.SettleAsync();
        Assert.Equal((SiteOrderStatus.Refunded, 1), (scene.Order.Status, scene.Alarm.Raised.Count));
    }

    [Fact]
    public async Task Let_in_after_it_paid_at_a_closed_door_the_buyer_gets_the_link_to_create_the_password()
    {
        var scene = await BoletoScene.IssuedAsync();
        await scene.MoveAsync("Blocked");
        await scene.BankPaysAsync();
        scene.Journal.Clear();

        await scene.MoveAsync("Allowed");

        Assert.Equal(["begin", "mail:OrderPaid", "audit:order.entry.allowed", "commit"], scene.Journal);
    }

    [Fact]
    public async Task Paid_after_it_was_kept_out_a_company_is_again_for_the_operation_to_decide()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.MoveAsync("Blocked");
        Assert.Equal(0, (await scene.CountAsync()).Value);

        scene.Clock.Now = scene.Clock.Now.AddHours(3);
        await scene.BankPaysAsync();
        Assert.Equal((EntryStatus.Blocked, true, 1), (scene.Order.Entry, scene.Order.IsPaidAfterBlocked, (await scene.CountAsync()).Value));

        // kept out after it paid, as one whose time is over, there is nothing left to decide
        await scene.MoveAsync("Allowed");
        scene.Clock.Now = scene.Clock.Now.AddDays(40);
        await scene.MoveAsync("Blocked");
        Assert.Equal((false, 0), (scene.Order.IsPaidAfterBlocked, (await scene.CountAsync()).Value));
    }

    [Fact]
    public async Task A_boleto_past_its_day_is_overdue_until_somebody_says_it_was_paid()
    {
        var scene = await BoletoScene.WaitingAsync();
        Assert.False((await scene.ListAsync()).Value.Lines.Items[0].IsOverdue);

        // the last minute of the due day in Brasília is already the next day in UTC
        scene.Clock.Now = new DateTimeOffset(2026, 12, 15, 2, 59, 0, TimeSpan.Zero);
        Assert.False((await scene.ListAsync()).Value.Lines.Items[0].IsOverdue);
        scene.Clock.Now = new DateTimeOffset(2026, 12, 15, 3, 0, 0, TimeSpan.Zero);
        Assert.True((await scene.ListAsync()).Value.Lines.Items[0].IsOverdue);

        Assert.False((await scene.SayAsync("Paid")).Value.IsOverdue);
    }

    [Fact]
    public async Task A_company_inside_that_left_the_boleto_owes_from_the_day_it_bought_as_in_the_finance()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.ChangeAsync("pix");
        scene.Clock.Now = scene.Clock.Now.AddDays(1);
        Assert.False((await scene.ListAsync()).Value.Lines.Items[0].IsOverdue);

        await scene.MoveAsync("Allowed");
        Assert.True((await scene.ListAsync()).Value.Lines.Items[0].IsOverdue);
    }

    [Fact]
    public async Task A_boleto_the_banks_refused_is_over_for_the_operation_too()
    {
        var scene = await BoletoScene.WaitingAsync();
        Assert.False((await scene.ListAsync()).Value.Lines.Items[0].IsOver);

        scene.Gateway.Set(scene.Order.Charge!.Id, PaymentState.Ended);
        await scene.SettleAsync();

        var line = (await scene.ListAsync()).Value.Lines.Items[0];
        Assert.Equal((true, false), (line.IsOver, line.IsOverdue));
    }
}
