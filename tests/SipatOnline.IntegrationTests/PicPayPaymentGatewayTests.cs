using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Orders;
using SipatOnline.Tenancy.Infrastructure.Payments;

namespace SipatOnline.IntegrationTests;

/// <summary>The site's charges as PicPay takes them, and what its answers mean to an order.</summary>
public sealed class PicPayPaymentGatewayTests : IDisposable
{
    private static readonly SiteOrder Order = new(Guid.Parse("0198f3a1-0000-7000-8000-000000000001"), DateTimeOffset.UtcNow, SiteOrderStatus.Pending,
        CompanyPlan.Ouro, 150, 981m, new SiteBuyer("98765432000198", "Boa Safra S.A.", "boa-safra", "Ana Lima", "ana@boasafra.com.br", "11988887777"), PaymentMethod.Pix);

    private readonly PicPayStub picpay = new();
    private readonly AccountInMemory accounts = new();
    private readonly Signs signs = new();
    private readonly PicPayTokens tokens;
    private readonly HttpClient http;
    private readonly PicPayPaymentGateway gateway;

    public PicPayPaymentGatewayTests()
    {
        var options = Options.Create(new PicPayOptions());
        tokens = new PicPayTokens(options, TimeProvider.System);
        http = new HttpClient(picpay, false);
        gateway = new PicPayPaymentGateway(accounts, new PicPayClient(http, tokens, options, NullLogger<PicPayClient>.Instance), signs, options, TimeProvider.System);
    }

    [Fact]
    public async Task A_pix_is_charged_in_cents_under_the_orders_own_id_with_one_sign_in()
    {
        var charge = await gateway.ChargeAsync(Order, default);
        var again = await gateway.ChargeAsync(Order with { Charge = charge }, default);

        Assert.Equal(($"{Order.Id:N}-1", $"{Order.Id:N}-2"), (charge.Id, again.Id));
        Assert.Equal($"00020126-{charge.Id}", charge.PixCode);
        var body = picpay.Calls[1].Body!;
        Assert.Equal((98_100, 3_600), ((int)body["transactions"]![0]!["amount"]!, (int)body["transactions"]![0]!["pix"]!["expiration"]!));
        // PicPay refuses a name with a dot
        Assert.Equal("Boa Safra S A", (string?)body["customer"]!["name"]);
        Assert.Single(picpay.Calls, call => call.Call == "POST token");
    }

    [Fact]
    public async Task An_answer_that_is_lost_does_not_make_a_second_charge()
    {
        picpay.LoseAnswer = true;
        var charge = await gateway.ChargeAsync(Order, default);
        // a second click, while the first was still on its way
        var second = await gateway.ChargeAsync(Order, default);
        Assert.Equal((charge.Id, charge.PixCode), (second.Id, second.PixCode));
        Assert.Single(picpay.Charges);

        // the same order on another day: that charge is dead, and the next id is taken
        picpay.Charges[charge.Id]["transactions"]![0]!["transactionStatus"] = "EXPIRED";
        Assert.Equal($"{Order.Id:N}-2", (await gateway.ChargeAsync(Order, default)).Id);

        picpay.Failure = HttpStatusCode.InternalServerError;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(Order, default));
        Assert.Equal(PaymentFailure.Charge, signs.Last);
    }

    [Theory]
    [InlineData("PRE_AUTHORIZED", "PENDING", 0, PaymentState.Waiting)]
    [InlineData("PRE_AUTHORIZED", "EXPIRED", 0, PaymentState.Ended)]
    [InlineData("CANCELED", "CANCELED", 0, PaymentState.Ended)]
    [InlineData("PAID", "PAID", 0, PaymentState.Paid)]
    [InlineData("PAID", "PARTIALLY_REFUNDED", 100, PaymentState.Paid)]
    [InlineData("PAID", "PAID", 98_100, PaymentState.Returned)]
    [InlineData("PAID", "CHARGEBACK", 0, PaymentState.Returned)]
    public async Task The_state_of_a_charge_is_read_from_picpay(string charge, string transaction, int refunded, PaymentState expected)
    {
        var id = (await gateway.ChargeAsync(Order, default)).Id;
        var kept = picpay.Charges[id];
        kept["chargeStatus"] = charge;
        kept["refundedAmount"] = refunded;
        kept["transactions"]![0]!["transactionStatus"] = transaction;

        Assert.Equal(new GatewayPayment(id, Order.Id, 981m, expected), await gateway.FindAsync(id, default));
    }

    [Fact]
    public async Task What_is_not_the_sites_is_not_asked_about_and_one_unknown_is_nothing()
    {
        Assert.Null(await gateway.FindAsync("assinatura-da-academia", default));
        Assert.Null(await gateway.FindAsync($"{Order.Id:N}-1/refund", default));
        Assert.Empty(picpay.Calls);
        Assert.Null(await gateway.FindAsync($"{Order.Id:N}-9", default));
    }

    [Fact]
    public async Task Only_the_accounts_own_secrets_open_it()
    {
        Assert.True(await gateway.AcceptsAsync(accounts.Kept!, default));
        Assert.False(await gateway.AcceptsAsync(accounts.Kept! with { ClientSecret = "outro" }, default));
        Assert.True(await gateway.IsAuthenticAsync("aviso", default));
        Assert.False(await gateway.IsAuthenticAsync("avisO", default));

        accounts.Kept = null;
        Assert.False(await gateway.IsAuthenticAsync("aviso", default));
        Assert.Equal(new PaymentsState(false, false), await gateway.StateAsync(default));
    }

    [Fact]
    public void What_is_sealed_opens_only_with_the_same_key_and_unchanged()
    {
        var vault = Vault(new byte[32]);
        var seal = vault.Seal("segredo");
        Assert.Equal("segredo", vault.Open(seal));
        Assert.NotEqual(seal, vault.Seal("segredo"));

        var bytes = Convert.FromBase64String(seal);
        bytes[^1] ^= 1;
        Assert.Null(vault.Open(Convert.ToBase64String(bytes)));
        Assert.Null(Vault([.. Enumerable.Repeat((byte)7, 32)]).Open(seal));
        Assert.False(Vault(new byte[16]).IsOn);
    }

    public void Dispose()
    {
        http.Dispose();
        tokens.Dispose();
        picpay.Dispose();
    }

    private static PaymentVault Vault(byte[] key) => new(Options.Create(new PaymentVaultOptions { Key = Convert.ToBase64String(key) }));

    private sealed class Signs : IPaymentPulse
    {
        public PaymentFailure? Last { get; private set; }

        public Task<PaymentPulse?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<PaymentPulse?>(null);

        public Task NoticedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task AnsweredAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task ChargedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task FailedAsync(PaymentFailure failure, CancellationToken cancellationToken)
        {
            Last = failure;
            return Task.CompletedTask;
        }
    }

    private sealed class AccountInMemory : IPaymentAccountStore
    {
        public PaymentAccount? Kept { get; set; } = new(PicPayStub.ClientId, PicPayStub.ClientSecret, "aviso", true, DateTimeOffset.UnixEpoch);

        public bool CanKeep => true;

        public Task<PaymentAccount?> FindAsync(CancellationToken cancellationToken) => Task.FromResult(Kept);

        public Task SaveAsync(PaymentAccount account, CancellationToken cancellationToken)
        {
            Kept = account;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(CancellationToken cancellationToken)
        {
            Kept = null;
            return Task.CompletedTask;
        }
    }
}
