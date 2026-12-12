using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.IntegrationTests;

/// <summary>What is said to Asaas and what is understood of its answers. Needs no database and no network.</summary>
public sealed class AsaasPaymentGatewayTests : IDisposable
{
    private const string Token = "um-token-de-aviso-com-mais-de-32-caracteres";

    private readonly AsaasStub asaas = new();
    private readonly HttpClient http;
    private readonly AsaasPaymentGateway gateway;

    public AsaasPaymentGatewayTests()
    {
        var options = new AsaasOptions { ApiKey = AsaasStub.Key, WebhookToken = Token };
        http = new HttpClient(asaas) { BaseAddress = new Uri(options.BaseUrl) };
        http.DefaultRequestHeaders.TryAddWithoutValidation("access_token", options.ApiKey);
        // one in the morning in London is still the day before in Brasília
        gateway = new AsaasPaymentGateway(http, Options.Create(options), new At(new DateTimeOffset(2026, 12, 12, 1, 0, 0, TimeSpan.Zero)),
            NullLogger<AsaasPaymentGateway>.Instance);
    }

    [Fact]
    public async Task A_pix_is_charged_to_the_company_by_tomorrow_and_brings_its_code()
    {
        var order = Order(PaymentMethod.Pix);

        var charge = await gateway.ChargeAsync(order, CancellationToken.None);

        Assert.Equal(new PaymentCharge("pay_1", "https://sandbox.asaas.com/i/pay_1", null, "00020126-pay_1"), charge);
        Assert.Equal(["POST customers", "POST payments", "GET payments/pay_1/pixQrCode"], asaas.Calls.Select(call => call.Call));
        var customer = asaas.Calls[0].Body!;
        Assert.Equal(("Boa Safra", "11222333000181", true), ((string?)customer["name"], (string?)customer["cpfCnpj"], (bool)customer["notificationDisabled"]!));
        var payment = asaas.Calls[1].Body!;
        Assert.Equal(("cus_1", "PIX", 981m, "2026-12-12", order.Id.ToString("D")), ((string?)payment["customer"], (string?)payment["billingType"],
            (decimal)payment["value"]!, (string?)payment["dueDate"], (string?)payment["externalReference"]));
    }

    [Fact]
    public async Task A_boleto_has_time_to_be_approved_and_a_card_goes_to_the_gateways_page()
    {
        var boleto = await gateway.ChargeAsync(Order(PaymentMethod.Boleto), CancellationToken.None);
        var card = await gateway.ChargeAsync(Order(PaymentMethod.Card), CancellationToken.None);

        Assert.Equal(("https://sandbox.asaas.com/b/pdf/pay_1", "2026-12-14"), (boleto.BoletoUrl, (string?)asaas.Calls[1].Body!["dueDate"]));
        Assert.Equal(("https://sandbox.asaas.com/i/pay_2", "CREDIT_CARD", null), (card.PageUrl, (string?)asaas.Calls[3].Body!["billingType"], card.PixCode));
    }

    [Theory]
    [InlineData(PaymentMethod.Pix, "PENDING", PaymentState.Waiting)]
    [InlineData(PaymentMethod.Pix, "CONFIRMED", PaymentState.Waiting)]
    [InlineData(PaymentMethod.Pix, "RECEIVED", PaymentState.Paid)]
    [InlineData(PaymentMethod.Card, "CONFIRMED", PaymentState.Paid)]
    [InlineData(PaymentMethod.Boleto, "OVERDUE", PaymentState.Waiting)]
    [InlineData(PaymentMethod.Boleto, "RECEIVED", PaymentState.Paid)]
    [InlineData(PaymentMethod.Card, "REFUNDED", PaymentState.Returned)]
    [InlineData(PaymentMethod.Card, "CHARGEBACK_REQUESTED", PaymentState.Returned)]
    [InlineData(PaymentMethod.Card, "SOMETHING_NEW", PaymentState.Waiting)]
    public async Task The_state_of_a_payment_is_read_in_three_answers(PaymentMethod method, string status, PaymentState state)
    {
        var order = Order(method);
        await gateway.ChargeAsync(order, CancellationToken.None);
        asaas.Payments["pay_1"]["status"] = status;

        Assert.Equal(new GatewayPayment("pay_1", order.Id, 981m, state), await gateway.FindAsync("pay_1", CancellationToken.None));
    }

    [Fact]
    public async Task A_payment_asaas_does_not_know_is_none_and_a_refusal_is_an_error()
    {
        Assert.Null(await gateway.FindAsync("pay_9", CancellationToken.None));

        asaas.Failure = HttpStatusCode.Unauthorized;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.FindAsync("pay_9", CancellationToken.None));
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(Order(PaymentMethod.Pix), CancellationToken.None));
    }

    [Fact]
    public void Only_the_agreed_secret_makes_a_notice_authentic()
    {
        Assert.True(gateway.IsAuthentic(Token));
        Assert.False(gateway.IsAuthentic(Token + "x"));
        Assert.False(gateway.IsAuthentic(""));
        Assert.False(gateway.IsAuthentic(null));

        var off = new AsaasPaymentGateway(http, Options.Create(new AsaasOptions()), TimeProvider.System, NullLogger<AsaasPaymentGateway>.Instance);
        Assert.False(off.IsOn);
        Assert.False(off.IsAuthentic(""));
    }

    public void Dispose()
    {
        http.Dispose();
        asaas.Dispose();
    }

    private static SiteOrder Order(PaymentMethod method) => new(Guid.NewGuid(), DateTimeOffset.UnixEpoch, SiteOrderStatus.Pending, CompanyPlan.Ouro, 150, 981m,
        new SiteBuyer("11222333000181", "Boa Safra", "boa-safra", "Ana Lima", "ana@boasafra.com.br", "11988887777"), method);

    private sealed class At(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
