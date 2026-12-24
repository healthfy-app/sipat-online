using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// The boleto as a charge: issued, replaced, taken back and paid late, so that an order is never paid twice unnoticed.
/// </summary>
public sealed class BoletoChargeTests
{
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
    public async Task A_boleto_that_reaches_the_order_after_it_was_deleted_is_not_offered()
    {
        var scene = new BoletoScene();
        scene.Gateway.Card = true;
        Assert.True((await scene.PlaceAsync(BoletoScene.Good with { Method = "pix" })).IsSuccess);
        // the buyer asks for a boleto in another tab: the gateway deletes it to make the card's charge, and only then the order keeps it
        scene.Orders.BeforeCharge = async () => scene.Gateway.Set((await scene.ChangeAsync("boleto")).Value.Order.Charge!.Id, PaymentState.Ended);

        var order = (await scene.ChangeAsync("card")).Value.Order;

        Assert.Equal((PaymentMethod.Boleto, true), (order.Method, order.Charge!.IsOverAt(scene.Clock.Now)));
        Assert.Equal(scene.Order, order);
        Assert.All(scene.Gateway.Payments, payment => Assert.Equal(PaymentState.Ended, payment.State));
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

        // the operation turned the boletos off, or changed the account: Asaas is not asked any more, and the banks go on
        scene.Gateway.Forget(boleto.Id);
        Refused.With(await scene.ChangeAsync("pix"), "order.boleto.unreachable", ErrorKind.Conflict);
        Assert.Equal(boleto, scene.Order.Charge);
        Assert.Empty(scene.Gateway.Payments);

        // after its last day nobody can pay it
        scene.Clock.Now = boleto.Until!.Value;
        Assert.Equal(PaymentMethod.Pix, (await scene.ChangeAsync("pix")).Value.Order.Method);
    }

    [Fact]
    public async Task A_payment_takes_back_every_other_charge_of_the_order()
    {
        var scene = await BoletoScene.IssuedAsync();
        // the order moved on to a Pix while the boleto was being issued: nobody holds that boleto, and the bank shows it
        scene.Gateway.TakesBack = false;
        scene.Clock.Now = scene.Order.Charge!.Until!.Value;
        var boleto = scene.Order.Charge.Id;
        await scene.ChangeAsync("pix");
        scene.Gateway.TakesBack = true;

        await scene.BankPaysAsync();

        Assert.Equal([(scene.Order.Id, (string?)scene.Order.Charge!.Id)], scene.Loose.Cleared);
        Assert.Equal([boleto], scene.Gateway.Cancelled);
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

        // paid at the bank at the very moment it was taken back
        scene.Gateway.Set(first, PaymentState.Paid);
        await scene.SettleAsync(first);

        Assert.Equal((OrderPaymentStatus.Paid, first), (scene.Order.Payment, scene.Order.Charge!.Id));
        Assert.Contains(second, scene.Gateway.Cancelled);
        Assert.Empty(scene.Alarm.Raised);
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
