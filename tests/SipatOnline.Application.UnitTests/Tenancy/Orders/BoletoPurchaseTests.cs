using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>A purchase by boleto: the company is made before the payment and waits at the door, and a payment opens it.</summary>
public sealed class BoletoPurchaseTests
{
    [Fact]
    public async Task The_boleto_comes_with_its_line_the_entry_starts_to_wait_and_the_e_mail_leaves()
    {
        var scene = new BoletoScene();

        var view = (await scene.PlaceAsync(BoletoScene.Good)).Value;

        Assert.Equal((PaymentMethod.Boleto, FakePaymentGateway.Slip), (view.Order.Method, view.Order.Charge!.Boleto));
        Assert.Equal((SiteOrderStatus.Pending, EntryStatus.Waiting), (scene.Order.Status, scene.Order.Entry));
        // the buyer's page offers the password by this answer: it is the order as it was kept, and not as it was asked
        Assert.Equal(scene.Order, view.Order);
        Assert.Equal(["mail:BoletoIssued"], scene.Journal);
        Assert.Equal([BoletoScene.Address], scene.Ceiling.Taken);
    }

    [Fact]
    public async Task The_password_is_created_before_the_payment_and_the_company_waits_at_the_door()
    {
        var scene = await BoletoScene.IssuedAsync();

        var opened = (await scene.ActivateAsync()).Value;

        var tenant = Assert.Single(scene.Tenants.Tenants);
        Assert.Equal((SiteOrderStatus.Pending, EntryStatus.Waiting, (Guid?)tenant.Id.Value), (opened.Order.Status, opened.Order.Entry, scene.Order.CompanyId));
        Assert.False(scene.Companies.Saved!.IsActive);
        Assert.Equal((150, CompanyScene.Now), (scene.Companies.Saved.MaxPeople, scene.Order.EntryAt));
        // the operation is told, and nobody is welcomed to a portal that does not answer yet
        Assert.Equal(["begin", "add", "admin", "audit:tenant.bought", "settings", "mail:EntryRequested", "commit"], scene.Journal);

        Refused.With(await scene.ActivateAsync(), "order.already_used", ErrorKind.Conflict);
        Assert.Single(scene.Tenants.Tenants);
    }

    [Fact]
    public async Task A_payment_opens_the_door_of_a_company_that_waits()
    {
        var scene = await BoletoScene.WaitingAsync();

        await scene.BankPaysAsync();

        Assert.Equal((SiteOrderStatus.Active, EntryStatus.Allowed, false), (scene.Order.Status, scene.Order.Entry, scene.Order.PaidByHand));
        Assert.True(scene.Companies.Saved!.IsActive);
        Assert.Equal(["begin", "audit:tenant.reactivated", "settings", "mail:PortalOpened", "mail:OrderPaid", "mail:OrderSold", "commit"], scene.Journal);
        Assert.Equal(scene.Clock.Now + TimeSpan.FromMinutes(12), scene.Mails.Rows.Single(row => row.Kind == SiteMailKind.PortalOpened).DueAt);
    }

    [Fact]
    public async Task A_payment_does_not_open_the_door_the_operation_closed()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.MoveAsync("Blocked");

        await scene.BankPaysAsync();

        Assert.Equal((SiteOrderStatus.Active, EntryStatus.Blocked), (scene.Order.Status, scene.Order.Entry));
        Assert.False(scene.Companies.Saved!.IsActive);
        Assert.DoesNotContain(scene.Mails.Rows, row => row.Kind == SiteMailKind.PortalOpened);
    }

    [Fact]
    public async Task Paid_or_let_in_before_the_password_the_company_is_born_open()
    {
        var paid = await BoletoScene.IssuedAsync();
        await paid.BankPaysAsync();
        Assert.Equal((SiteOrderStatus.Paid, EntryStatus.Allowed), (paid.Order.Status, paid.Order.Entry));
        Assert.Equal(SiteOrderStatus.Active, (await paid.ActivateAsync()).Value.Order.Status);
        Assert.True(paid.Companies.Saved!.IsActive);

        var allowed = await BoletoScene.IssuedAsync();
        await allowed.MoveAsync("Allowed");
        allowed.Journal.Clear();
        Assert.Equal(SiteOrderStatus.Pending, (await allowed.ActivateAsync()).Value.Order.Status);
        Assert.True(allowed.Companies.Saved!.IsActive);
        Assert.Equal("mail:PortalOpened", allowed.Journal[^2]);
    }

    [Fact]
    public async Task A_payment_that_comes_while_the_password_is_being_created_is_seen()
    {
        var scene = await BoletoScene.IssuedAsync();
        scene.Orders.BeforeActive = async () => await scene.BankPaysAsync();

        var opened = (await scene.ActivateAsync()).Value;

        Assert.Equal((SiteOrderStatus.Active, EntryStatus.Allowed), (opened.Order.Status, opened.Order.Entry));
        Assert.True(scene.Companies.Saved!.IsActive);
        Assert.Contains("mail:PortalOpened", scene.Journal);
        Assert.DoesNotContain("mail:EntryRequested", scene.Journal);
    }

    [Fact]
    public async Task A_company_the_operation_refused_is_not_created()
    {
        var scene = await BoletoScene.IssuedAsync();
        await scene.MoveAsync("Blocked");
        scene.Journal.Clear();

        Refused.With(await scene.ActivateAsync(), "order.entry.blocked", ErrorKind.Conflict);
        Assert.Empty(scene.Tenants.Tenants);
        Assert.Equal(["begin"], scene.Journal);
    }

    [Fact]
    public async Task A_boleto_that_cannot_be_issued_is_refused_before_any_charge()
    {
        var scene = new BoletoScene();

        // the CNPJ with letters that exists since 2026, as the tax office's own example writes it
        Refused.With(await scene.PlaceAsync(BoletoScene.Good with { Cnpj = "12.ABC.345/01DE-35" }), "order.boleto.document", ErrorKind.Unprocessable);
        scene.Ceiling.Left = 0;
        Refused.With(await scene.PlaceAsync(BoletoScene.Good), "order.boleto.crowded", ErrorKind.TooManyRequests);
        scene.Gateway.Boletos = false;
        Refused.With(await scene.PlaceAsync(BoletoScene.Good), "order.invalid", ErrorKind.Validation);

        Assert.Empty(scene.Gateway.Payments);
        Assert.DoesNotContain(scene.Orders.All, order => order.Entry != EntryStatus.None);
    }

    [Fact]
    public async Task The_site_sells_by_boleto_without_the_pix()
    {
        var scene = new BoletoScene();
        scene.Gateway.Pix = false;

        Assert.True((await scene.PlaceAsync(BoletoScene.Good)).IsSuccess);
        Refused.With(await scene.ChangeAsync("pix"), "order.invalid", ErrorKind.Validation);
    }

    [Fact]
    public async Task An_order_that_leaves_the_pix_for_a_boleto_says_at_once_that_the_password_does_not_wait()
    {
        var scene = new BoletoScene();
        await scene.PlaceAsync(BoletoScene.Good with { Method = "pix" });

        var view = (await scene.ChangeAsync("boleto")).Value;

        Assert.Equal((PaymentMethod.Boleto, EntryStatus.Waiting), (view.Order.Method, view.Order.Entry));
        Assert.Equal(scene.Order, view.Order);
    }

    [Fact]
    public async Task A_boleto_the_banks_did_not_register_gives_way_to_another_and_its_line_leaves_again()
    {
        var scene = await BoletoScene.IssuedAsync();
        var first = scene.Order.Charge!.Id;
        scene.Gateway.Set(first, PaymentState.Ended);

        await scene.SettleAsync();
        Assert.Equal(scene.Clock.Now, scene.Order.Charge!.Until);

        scene.Journal.Clear();
        await scene.ChangeAsync("boleto");
        Assert.NotEqual(first, scene.Order.Charge.Id);
        Assert.Equal(["mail:BoletoIssued"], scene.Journal);
        Assert.Empty(scene.Gateway.Cancelled);
    }

    [Fact]
    public async Task Another_way_to_pay_takes_the_boleto_back_and_leaves_the_entry_as_it_was()
    {
        var scene = await BoletoScene.IssuedAsync();
        var boleto = scene.Order.Charge!.Id;
        await scene.MoveAsync("Allowed");

        await scene.ChangeAsync("pix");

        Assert.Equal((PaymentMethod.Pix, EntryStatus.Allowed), (scene.Order.Method, scene.Order.Entry));
        Assert.Null(scene.Order.Charge!.Boleto);
        Assert.Equal([boleto], scene.Gateway.Cancelled);
    }

    [Fact]
    public async Task Nothing_takes_the_place_of_a_boleto_that_could_still_be_paid()
    {
        var scene = await BoletoScene.IssuedAsync();
        var boleto = scene.Order.Charge!;
        scene.Gateway.TakesBack = false;
        Refused.With(await scene.ChangeAsync("pix"), "order.boleto.open", ErrorKind.Conflict);

        // the operation turned the boletos off, or changed the account: PicPay is not asked any more, and the banks go on
        scene.Gateway.Forget(boleto.Id);
        Refused.With(await scene.ChangeAsync("pix"), "order.boleto.unreachable", ErrorKind.Conflict);
        Assert.Equal(boleto, scene.Order.Charge);
        Assert.Empty(scene.Gateway.Payments);

        // after its last day nobody can pay it
        scene.Clock.Now = boleto.Until!.Value;
        Assert.Equal(PaymentMethod.Pix, (await scene.ChangeAsync("pix")).Value.Order.Method);
    }

    [Fact]
    public async Task A_boleto_that_never_reached_the_order_is_taken_back_before_a_pix_or_a_card()
    {
        var scene = new BoletoScene();
        scene.Gateway.Card = new CardTerms("98765432000198", "tok-do-checkout-9f3a");
        scene.Gateway.Charges = false;
        Refused.With(await scene.PlaceAsync(BoletoScene.Good), "order.gateway.down", ErrorKind.Unavailable);
        (scene.Gateway.Charges, scene.Loose.IsThere, scene.Loose.Leaves) = (true, true, false);

        Refused.With(await scene.ChangeAsync("pix"), "order.boleto.loose", ErrorKind.Conflict);
        Refused.With(await scene.PayByCardAsync(), "order.boleto.loose", ErrorKind.Conflict);
        Assert.Empty(scene.Gateway.Payments);
        Assert.Empty(scene.Gateway.Cards);

        scene.Loose.Leaves = true;
        Assert.True((await scene.ChangeAsync("pix")).IsSuccess);
        Assert.Equal([scene.Order.Id], scene.Loose.Cleared);
    }

    [Fact]
    public async Task A_payment_by_another_charge_takes_back_the_boleto_that_never_reached_the_order()
    {
        var scene = new BoletoScene();
        await scene.PlaceAsync(BoletoScene.Good with { Method = "pix" });
        scene.Gateway.Charges = false;
        Refused.With(await scene.ChangeAsync("boleto"), "order.gateway.down", ErrorKind.Unavailable);
        scene.Loose.IsThere = true;

        await scene.BankPaysAsync();

        Assert.Equal((SiteOrderStatus.Paid, PaymentMethod.Pix), (scene.Order.Status, scene.Order.Method));
        Assert.Equal([scene.Order.Id], scene.Loose.Cleared);
    }

    [Fact]
    public async Task A_click_that_waits_for_the_same_boleto_is_not_one_more()
    {
        var scene = new BoletoScene();
        scene.Gateway.Charges = false;
        await scene.PlaceAsync(BoletoScene.Good);
        scene.Loose.IsThere = true;
        await scene.ChangeAsync("boleto");
        await scene.ChangeAsync("boleto");

        Assert.Single(scene.Ceiling.Taken);
    }

    [Fact]
    public async Task A_boleto_taken_back_is_over_even_when_the_gateway_is_away_right_after()
    {
        var scene = await BoletoScene.IssuedAsync();
        scene.Gateway.AfterCancel = () => scene.Gateway.Down = true;

        Refused.With(await scene.ChangeAsync("pix"), "order.gateway.down", ErrorKind.Unavailable);

        Assert.True(scene.Order.Charge!.IsOverAt(scene.Clock.Now));
    }

    [Fact]
    public async Task A_boleto_taken_back_is_not_offered_again_when_the_other_way_to_pay_fails()
    {
        var scene = await BoletoScene.IssuedAsync();
        var boleto = scene.Order.Charge!.Id;
        scene.Gateway.Charges = false;

        Refused.With(await scene.ChangeAsync("pix"), "order.gateway.down", ErrorKind.Unavailable);

        Assert.Equal((boleto, true), (scene.Order.Charge!.Id, scene.Order.Charge.IsOverAt(scene.Clock.Now)));
        scene.Gateway.Charges = true;
        Assert.NotEqual(boleto, (await scene.ChangeAsync("boleto")).Value.Order.Charge!.Id);
    }

    [Fact]
    public async Task An_older_boleto_that_pays_the_order_takes_back_the_one_in_its_place()
    {
        var scene = await BoletoScene.IssuedAsync();
        var first = scene.Order.Charge!.Id;
        await scene.ChangeAsync("pix");
        await scene.ChangeAsync("boleto");
        var second = scene.Order.Charge!.Id;
        Assert.DoesNotContain(second, scene.Gateway.Cancelled);

        // paid at the bank before the banks knew that it had been taken back
        scene.Gateway.Set(first, PaymentState.Paid);
        await scene.SettleAsync(first);

        Assert.Equal((OrderPaymentStatus.Paid, first), (scene.Order.Payment, scene.Order.Charge!.Id));
        Assert.Contains(second, scene.Gateway.Cancelled);
        Assert.Empty(scene.Alarm.Raised);
    }

    [Fact]
    public async Task A_card_waits_for_the_gateway_to_take_the_boleto_back_and_not_for_the_banks()
    {
        var scene = await BoletoScene.IssuedAsync();
        scene.Gateway.Card = new CardTerms("98765432000198", "tok-do-checkout-9f3a");
        scene.Gateway.TakesBack = false;
        Refused.With(await scene.PayByCardAsync(), "order.boleto.open", ErrorKind.Conflict);
        Assert.Empty(scene.Gateway.Cards);

        // taken back, the boleto goes on listed as waiting until the banks know of it
        scene.Gateway.TakesBack = true;
        var paid = await scene.PayByCardAsync();

        Assert.Equal((SiteOrderStatus.Paid, PaymentMethod.Card), (paid.Value.Order.Status, scene.Order.Method));
        Assert.Equal(EntryStatus.Allowed, scene.Order.Entry);
    }

    [Fact]
    public async Task A_boleto_paid_after_another_charge_paid_the_order_is_told_to_the_operation()
    {
        var scene = await BoletoScene.IssuedAsync();
        var boleto = scene.Order.Charge!.Id;
        await scene.ChangeAsync("pix");
        await scene.BankPaysAsync();

        scene.Gateway.Set(boleto, PaymentState.Paid);
        await scene.SettleAsync(boleto);

        Assert.Equal([boleto], scene.Alarm.Raised);
        Assert.Equal(PaymentMethod.Pix, scene.Order.Method);
    }

    [Fact]
    public async Task The_file_is_there_while_the_order_waits_for_the_boleto()
    {
        var scene = await BoletoScene.IssuedAsync();
        var boletos = new FakeBoletoGateway();

        Assert.Equal($"boleto-{scene.Order.Number}.pdf", (await scene.FileAsync(boletos)).Value.Name);
        boletos.File = null;
        Refused.With(await scene.FileAsync(boletos), "order.boleto.file", ErrorKind.Unavailable);
        boletos.Down = true;
        Refused.With(await scene.FileAsync(boletos), "order.boleto.file", ErrorKind.Unavailable);

        await scene.BankPaysAsync();
        Refused.With(await scene.FileAsync(new FakeBoletoGateway()), "order.not_found", ErrorKind.NotFound);
    }
}
