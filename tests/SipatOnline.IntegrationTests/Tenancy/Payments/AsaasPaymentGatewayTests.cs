using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Payments;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.IntegrationTests.Tenancy.Payments;

/// <summary>What is said to Asaas and what is understood of its answers. Needs no database and no network.</summary>
public sealed class AsaasPaymentGatewayTests : IDisposable
{
    private const string Token = "um-token-de-aviso-com-mais-de-32-caracteres";

    private readonly AsaasStub asaas = new();
    private readonly HttpClient http;
    private readonly AsaasKept account = new(new PaymentAccount(AsaasStub.Key, Token, DateTimeOffset.UnixEpoch, new PaymentWays(true, true, true, 5)));
    private readonly AsaasPaymentGateway gateway;

    public AsaasPaymentGatewayTests()
    {
        var options = Options.Create(new AsaasOptions { BoletoLineEvery = TimeSpan.Zero });
        http = new HttpClient(asaas);
        // one in the morning in London is still the day before in Brasília: Friday, the 11th
        gateway = new AsaasPaymentGateway(account, new AsaasClient(http, options, NullLogger<AsaasClient>.Instance), new OrderTurns(), account, options,
            new At(new DateTimeOffset(2026, 12, 12, 1, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task A_pix_is_charged_to_the_company_by_tomorrow_and_brings_its_code()
    {
        var order = Order(PaymentMethod.Pix);

        var charge = await gateway.ChargeAsync(order, CancellationToken.None);

        Assert.Equal(new PaymentCharge("pay_1", null, null, "00020126-pay_1", new DateTimeOffset(2026, 12, 13, 1, 0, 0, TimeSpan.Zero)), charge);
        var customer = Body("POST customers");
        Assert.Equal(("Boa Safra", "11222333000181", true), ((string?)customer["name"], (string?)customer["cpfCnpj"], (bool)customer["notificationDisabled"]!));
        // a landline is not a mobile for Asaas, and it has nobody to call
        Assert.False(customer.ContainsKey("mobilePhone"));
        var payment = Body("POST payments");
        Assert.Equal(("cus_1", "PIX", 981m, "2026-12-12", order.Id.ToString("D")), ((string?)payment["customer"], (string?)payment["billingType"],
            (decimal)payment["value"]!, (string?)payment["dueDate"], (string?)payment["externalReference"]));
        Assert.Equal(["charged"], account.Signs);
    }

    [Fact]
    public async Task A_boleto_brings_its_line_and_its_file_and_a_card_goes_to_asaass_own_page()
    {
        var boleto = await gateway.ChargeAsync(Order(PaymentMethod.Boleto), CancellationToken.None);
        var card = await gateway.ChargeAsync(Order(PaymentMethod.Card), CancellationToken.None);

        // five days on from a Friday
        Assert.Equal(new BoletoSlip(AsaasStub.Line, new DateOnly(2026, 12, 16)), boleto.Boleto);
        Assert.Equal(AsaasStub.File, await gateway.FileAsync(boleto.Id, CancellationToken.None));
        Assert.Equal(("https://sandbox.asaas.com/i/pay_2", null, null), (card.PageUrl, card.PixCode, card.Boleto));
        Assert.Equal("CREDIT_CARD", (string?)asaas.Payments["pay_2"]["billingType"]);
    }

    [Fact]
    public async Task Nobody_waits_at_the_turn_of_the_order_for_the_line_of_a_boleto()
    {
        var order = Order(PaymentMethod.Boleto);
        var line = new TaskCompletionSource();
        asaas.BeforeLine = line.Task;
        var charging = gateway.ChargeAsync(order, CancellationToken.None);

        await gateway.TakeBackAsync(order, "pay_1").WaitAsync(TimeSpan.FromSeconds(30));
        Assert.False(charging.IsCompleted);
        line.SetResult();

        Assert.Equal("pay_1", (await charging).Id);
    }

    [Fact]
    public async Task A_lost_answer_does_not_become_a_second_charge()
    {
        var order = Order(PaymentMethod.Boleto);
        asaas.LoseAnswer = true;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(order, CancellationToken.None));

        Assert.Equal("pay_1", (await gateway.ChargeAsync(order, CancellationToken.None)).Id);
        Assert.Single(asaas.Payments);
        Assert.Equal(["Charge", "charged"], account.Signs);
    }

    [Fact]
    public async Task A_boleto_nobody_holds_leaves_before_the_order_is_paid_another_way()
    {
        var order = Order(PaymentMethod.Boleto);
        asaas.LoseAnswer = true;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(order, CancellationToken.None));

        Assert.Equal("pay_2", (await gateway.ChargeAsync(order with { Method = PaymentMethod.Pix }, CancellationToken.None)).Id);
        Assert.Equal(PaymentState.Ended, (await gateway.FindAsync("pay_1", CancellationToken.None))!.State);
        Assert.Equal(PaymentState.Waiting, (await gateway.FindAsync("pay_2", CancellationToken.None))!.State);
    }

    [Fact]
    public async Task A_paid_order_keeps_one_charge_and_the_others_leave()
    {
        var order = Order(PaymentMethod.Pix);
        await gateway.ChargeAsync(order, CancellationToken.None);
        await gateway.ChargeAsync(order with { Method = PaymentMethod.Card }, CancellationToken.None);
        await gateway.ChargeAsync(Order(PaymentMethod.Pix), CancellationToken.None);

        await gateway.TakeBackAsync(order, "pay_2");

        Assert.Equal([true, false, false], asaas.Payments.Values.Select(payment => (bool)payment["deleted"]!));
    }

    [Fact]
    public async Task Taking_back_what_already_left_is_fine_and_what_was_paid_is_refused()
    {
        await gateway.ChargeAsync(Order(PaymentMethod.Pix), CancellationToken.None);
        await gateway.CancelAsync("pay_1", CancellationToken.None);
        await gateway.CancelAsync("pay_1", CancellationToken.None);

        await gateway.ChargeAsync(Order(PaymentMethod.Pix), CancellationToken.None);
        asaas.Payments["pay_2"]["status"] = "RECEIVED";
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.CancelAsync("pay_2", CancellationToken.None));
    }

    [Theory]
    [InlineData(PaymentMethod.Pix, "PENDING", PaymentState.Waiting)]
    [InlineData(PaymentMethod.Pix, "CONFIRMED", PaymentState.Waiting)]
    [InlineData(PaymentMethod.Pix, "RECEIVED", PaymentState.Paid)]
    [InlineData(PaymentMethod.Card, "CONFIRMED", PaymentState.Paid)]
    [InlineData(PaymentMethod.Card, "AWAITING_RISK_ANALYSIS", PaymentState.Checking)]
    [InlineData(PaymentMethod.Boleto, "OVERDUE", PaymentState.Waiting)]
    [InlineData(PaymentMethod.Boleto, "RECEIVED", PaymentState.Paid)]
    [InlineData(PaymentMethod.Card, "REFUNDED", PaymentState.Returned)]
    [InlineData(PaymentMethod.Card, "CHARGEBACK_REQUESTED", PaymentState.Returned)]
    [InlineData(PaymentMethod.Card, "AWAITING_CHARGEBACK_REVERSAL", PaymentState.Paid)]
    [InlineData(PaymentMethod.Card, "SOMETHING_NEW", PaymentState.Waiting)]
    public async Task The_state_of_a_payment_is_read(PaymentMethod method, string status, PaymentState state)
    {
        var order = Order(method);
        await gateway.ChargeAsync(order, CancellationToken.None);
        asaas.Payments["pay_1"]["status"] = status;

        Assert.Equal(new GatewayPayment("pay_1", order.Id, 981m, state, method), await gateway.FindAsync("pay_1", CancellationToken.None));
    }

    [Fact]
    public async Task The_paid_charges_of_the_site_are_listed_and_the_ones_of_something_else_are_not()
    {
        await gateway.ChargeAsync(Order(PaymentMethod.Boleto), CancellationToken.None);
        await gateway.ChargeAsync(Order(PaymentMethod.Boleto), CancellationToken.None);
        await gateway.ChargeAsync(Order(PaymentMethod.Boleto), CancellationToken.None);
        asaas.Payments["pay_1"]["status"] = "RECEIVED";
        asaas.Payments["pay_2"]["status"] = "RECEIVED";
        asaas.Payments["pay_2"]["externalReference"] = "consultoria de março";

        Assert.Equal(["pay_1"], await gateway.PaidSinceAsync(new DateOnly(2026, 12, 1), CancellationToken.None));
    }

    [Fact]
    public async Task A_charge_asaas_does_not_know_is_none_and_a_refusal_is_an_error()
    {
        Assert.Null(await gateway.FindAsync("pay_9", CancellationToken.None));
        // the id of an order charged by the gateway there was before is not even asked about
        Assert.Null(await gateway.FindAsync("7f1b-2", CancellationToken.None));
        Assert.Single(asaas.Calls);

        asaas.Failure = HttpStatusCode.Unauthorized;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.FindAsync("pay_9", CancellationToken.None));
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(Order(PaymentMethod.Pix), CancellationToken.None));
        Assert.Equal(["Charge"], account.Signs);
    }

    [Fact]
    public async Task A_key_is_accepted_refused_or_not_answered()
    {
        Assert.True(await gateway.AcceptsAsync(account.Kept!, CancellationToken.None));
        Assert.False(await gateway.AcceptsAsync(account.Kept! with { ApiKey = "$aact_hmlg_outra-chave" }, CancellationToken.None));
        asaas.Failure = HttpStatusCode.ServiceUnavailable;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.AcceptsAsync(account.Kept!, CancellationToken.None));
    }

    [Fact]
    public async Task Only_the_agreed_secret_makes_a_notice_authentic()
    {
        Assert.True(await gateway.IsAuthenticAsync(Token, CancellationToken.None));
        Assert.False(await gateway.IsAuthenticAsync(Token + "x", CancellationToken.None));
        Assert.False(await gateway.IsAuthenticAsync("", CancellationToken.None));
        Assert.False(await gateway.IsAuthenticAsync(null, CancellationToken.None));

        account.Kept = null;
        Assert.False(await gateway.IsAuthenticAsync(Token, CancellationToken.None));
        Assert.False((await gateway.StateAsync(CancellationToken.None)).On);
    }

    public void Dispose()
    {
        http.Dispose();
        asaas.Dispose();
    }

    private System.Text.Json.Nodes.JsonObject Body(string call) => asaas.Calls.Single(made => made.Call == call).Body!;

    private static SiteOrder Order(PaymentMethod method) => new(Guid.NewGuid(), DateTimeOffset.UnixEpoch, SiteOrderStatus.Pending, CompanyPlan.Ouro, 150, 981m,
        new SiteBuyer("11222333000181", "Boa Safra", "boa-safra", "Ana Lima", "ana@boasafra.com.br", "11988887777"), method);

    private sealed class At(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
