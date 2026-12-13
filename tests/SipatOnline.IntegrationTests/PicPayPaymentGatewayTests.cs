using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Adapters;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Orders;
using SipatOnline.Tenancy.Infrastructure.Payments;

namespace SipatOnline.IntegrationTests;

/// <summary>The site's charges as PicPay takes them, and what its answers mean to an order.</summary>
public sealed class PicPayPaymentGatewayTests : IDisposable
{
    private static readonly SiteOrder Order = new(Guid.Parse("0198f3a1-0000-7000-8000-000000000001"), DateTimeOffset.UtcNow, SiteOrderStatus.Pending,
        CompanyPlan.Ouro, 150, 981m, new SiteBuyer("98765432000198", "Boa Safra S.A.", "boa-safra", "Ana Lima", "ana@boasafra.com.br", "11988887777"), PaymentMethod.Pix);

    /// <summary>Any token but the ones PicPay's sandbox sets apart is of a card that pays.</summary>
    private const string Approved = "card_t/AIChh82EgN440hTW8vQq";
    private const string Address = "203.0.113.7";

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
        var client = new PicPayClient(http, tokens, options, NullLogger<PicPayClient>.Instance);
        var site = new SiteAddress(Options.Create(new SiteMailOptions { SiteUrl = "https://loja.sipat.test/" }), Options.Create(new TenantRuntimeOptions()));
        gateway = new PicPayPaymentGateway(accounts, client, new PicPayCards(client, signs, options, site, NullLogger<PicPayCards>.Instance), signs, options,
            TimeProvider.System);
    }

    [Fact]
    public async Task A_card_is_charged_once_under_the_id_the_order_keeps_and_only_its_token_passes_here()
    {
        var order = Attempt();

        Assert.Equal(CardAnswer.Paid, await gateway.ChargeCardAsync(order, Card(Approved, 3), default));

        var body = picpay.Calls.Single(call => call.Call == "POST charge/authorization").Body!;
        Assert.Equal(($"{Order.Id:N}-1", "GATEWAY", "https://loja.sipat.test"),
            ((string?)body["merchantChargeId"], (string?)body["paymentSource"], (string?)body["billingUrlAddress"]));
        var transaction = body["transactions"]![0]!;
        Assert.Equal(("CREDIT", 98_100, "SIPAT ONLINE"), ((string?)transaction["paymentType"], (int)transaction["amount"]!, (string?)transaction["softDescriptor"]));
        Assert.Equal((Approved, 3, "MERCHANT"), ((string?)transaction["credit"]!["temporaryCardToken"], (int)transaction["credit"]!["installmentNumber"]!,
            (string?)transaction["credit"]!["installmentType"]));
        Assert.Equal(("CNPJ", "98765432000198", "Boa Safra S A"),
            ((string?)body["customer"]!["documentType"], (string?)body["customer"]!["document"], (string?)body["customer"]!["name"]));
        Assert.Equal(Address, (string?)body["deviceInformation"]!["ip"]);
        Assert.Equal(new GatewayPayment(order.Charge!.Id, Order.Id, 981m, PaymentState.Paid), await gateway.FindAsync(order.Charge.Id, default));

        // asked again for the same charge, as after an answer that never came: PicPay refuses the id, and what it keeps tells
        Assert.Equal(CardAnswer.Paid, await gateway.ChargeCardAsync(order, Card(Approved, 3), default));
        Assert.Single(picpay.Charges);
        Assert.Null(signs.Last);
    }

    [Fact]
    public async Task One_payment_is_not_split_and_a_request_without_an_address_sends_no_device()
    {
        await gateway.ChargeCardAsync(Attempt(), new CardPayment(Approved, 1, null), default);

        var body = picpay.Calls.Single(call => call.Call == "POST charge/authorization").Body!;
        Assert.Equal((1, "NONE"), ((int)body["transactions"]![0]!["credit"]!["installmentNumber"]!, (string?)body["transactions"]![0]!["credit"]!["installmentType"]));
        Assert.False(body.ContainsKey("deviceInformation"));
    }

    [Theory]
    [InlineData("NÃO AUTORIZADA", CardRefusal.Declined)]
    [InlineData("VERIFIQUE OS DADOS DO CARTÃO", CardRefusal.WrongData)]
    [InlineData("CONTATE A CENTRAL DO SEU CARTÃO", CardRefusal.CallBank)]
    [InlineData("CONTATE A CENTRAL DO SEU CARTÃO - NÃO TENTE NOVAMENTE", CardRefusal.NeverThisCard)]
    [InlineData("FALHA DE COMUNICAÇÃO - TENTE MAIS TARDE", CardRefusal.BankAway)]
    [InlineData("falha de comunicacao - tente mais tarde", CardRefusal.BankAway)]
    [InlineData("", CardRefusal.Declined)]
    public async Task A_card_the_bank_denies_is_refused_with_what_the_buyer_can_do_about_it(string reason, CardRefusal expected)
    {
        picpay.DeniedReason = reason;
        Assert.Equal(CardAnswer.Refused(expected), await gateway.ChargeCardAsync(Attempt(), Card(PicPayStub.DeniedToken), default));

        // however PicPay answers a denial, with the charge or with a refusal of the request, what it keeps under the id tells the same
        picpay.DeniedStatus = HttpStatusCode.PaymentRequired;
        Assert.Equal(CardAnswer.Refused(expected), await gateway.ChargeCardAsync(Attempt(after: 1), Card(PicPayStub.DeniedToken), default));
        Assert.Equal(PaymentState.Ended, (await gateway.FindAsync($"{Order.Id:N}-2", default))!.State);
        // the bank said no; the account is fine
        Assert.Null(signs.Last);
    }

    [Fact]
    public async Task A_request_picpay_does_not_take_charges_nothing_and_the_operation_is_told()
    {
        Assert.Equal(CardAnswer.Refused(CardRefusal.NotTaken), await gateway.ChargeCardAsync(Attempt(), Card(PicPayStub.SpentToken), default));
        Assert.Empty(picpay.Charges);
        Assert.Equal(PaymentFailure.Charge, signs.Last);

        // a buyer PicPay would refuse is not even sent
        var calls = picpay.Calls.Count;
        var odd = Attempt() with { Buyer = Order.Buyer with { Email = "ana@boa safra" } };
        Assert.Equal(CardAnswer.Refused(CardRefusal.NotTaken), await gateway.ChargeCardAsync(odd, Card(Approved), default));
        Assert.Equal(calls, picpay.Calls.Count);
    }

    [Fact]
    public async Task An_account_picpay_does_not_sign_in_sends_no_card_and_leaves_nothing_to_wait_for()
    {
        accounts.Kept = accounts.Kept! with { ClientSecret = "trocado no painel" };

        // not "unknown", which would make the buyer wait for a card that never left
        Assert.Equal(CardAnswer.Refused(CardRefusal.NotTaken), await gateway.ChargeCardAsync(Attempt(), Card(Approved), default));

        Assert.Equal("POST token", Assert.Single(picpay.Calls).Call);
        Assert.Equal(PaymentFailure.Charge, signs.Last);
    }

    [Fact]
    public void What_ships_waits_for_a_card_longer_than_every_call_it_takes()
    {
        var options = new PicPayOptions();

        Assert.True(options.CardHold > options.Timeout * PicPayOptions.CallsOfACard);
    }

    [Fact]
    public async Task A_card_without_an_answer_is_asked_about_and_stays_unknown_only_while_picpay_does_not_tell()
    {
        // the charge was made and its answer was lost on the way
        picpay.LoseAnswer = true;
        Assert.Equal(CardAnswer.Paid, await gateway.ChargeCardAsync(Attempt(), Card(Approved), default));
        picpay.LoseAnswer = false;

        // PicPay failed by itself and keeps nothing yet: the card may still be charged
        Assert.Equal(CardAnswer.Unknown, await gateway.ChargeCardAsync(Attempt(after: 1), Card(PicPayStub.FailingToken), default));
        Assert.Equal(PaymentFailure.Charge, signs.Last);

        picpay.Failure = HttpStatusCode.BadGateway;
        Assert.Equal(CardAnswer.Unknown, await gateway.ChargeCardAsync(Attempt(after: 2), Card(Approved), default));
        Assert.Single(picpay.Charges);
    }

    [Fact]
    public async Task The_next_charge_of_a_card_follows_the_last_one_and_waits_longer_than_picpay_is_waited_for()
    {
        var first = gateway.NextCardCharge(Order)!;

        Assert.Equal(($"{Order.Id:N}-1", (string?)null, (string?)null), (first.Id, first.PageUrl, first.PixCode));
        Assert.True(first.Until > DateTimeOffset.UtcNow + new PicPayOptions().Timeout);
        Assert.Equal($"{Order.Id:N}-8", Attempt(after: 7).Charge!.Id);
        Assert.Null(gateway.NextCardCharge(Order with { Charge = new PaymentCharge($"{Order.Id:N}-999", null, null, null) }));

        // the site takes cards with the terms the account has, and none without
        Assert.Null((await gateway.StateAsync(default)).Card);
        var terms = new CardTerms("98765432000198", "tok-do-checkout", 3);
        accounts.Kept = accounts.Kept! with { Card = terms };
        Assert.Equal(new PaymentsState(true, true, terms), await gateway.StateAsync(default));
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

    [Fact]
    public async Task A_card_under_the_id_of_a_pix_whose_answer_was_lost_was_not_charged()
    {
        await gateway.ChargeAsync(Order, default);

        var answer = await gateway.ChargeCardAsync(Order with { Method = PaymentMethod.Card, Charge = gateway.NextCardCharge(Order) },
            new CardPayment("card_t/AIChh82EgN440hTW8vQq", 1, null), default);

        Assert.Equal(CardAnswer.Refused(CardRefusal.NotTaken), answer);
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

        Assert.Equal(new GatewayPayment(id, Order.Id, 981m, expected, PaymentMethod.Pix), await gateway.FindAsync(id, default));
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

    /// <summary>The order as it is when its card is sent: the try already kept as its charge, after so many charges before.</summary>
    private SiteOrder Attempt(int after = 0)
    {
        var order = after == 0 ? Order : Order with { Charge = new PaymentCharge($"{Order.Id:N}-{after}", null, null, null) };
        return order with { Method = PaymentMethod.Card, Charge = gateway.NextCardCharge(order) };
    }

    private static CardPayment Card(string token, int installments = 1) => new(token, installments, Address);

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

        public Task SetCardAsync(CardTerms? card, CancellationToken cancellationToken)
        {
            Kept = Kept! with { Card = card };
            return Task.CompletedTask;
        }

        public Task RemoveAsync(CancellationToken cancellationToken)
        {
            Kept = null;
            return Task.CompletedTask;
        }
    }
}
