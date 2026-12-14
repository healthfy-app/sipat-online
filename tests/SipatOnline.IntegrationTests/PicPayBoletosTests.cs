using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.IntegrationTests;

/// <summary>The site's boletos as PicPay takes them, and what its answers mean to an order. Needs no database.</summary>
public sealed class PicPayBoletosTests : IDisposable
{
    private static readonly SiteOrder Order = new(Guid.Parse("0198f3a1-0000-7000-8000-000000000001"), Clock.Monday, SiteOrderStatus.Pending,
        CompanyPlan.Ouro, 150, 981m, new SiteBuyer("98765432000198", "Boa Safra S.A.", "boa-safra", "Ana Lima", "ana@boasafra.com.br", "11988887777"), PaymentMethod.Boleto);

    private static readonly IOptions<PicPayOptions> Terms = Options.Create(new PicPayOptions { BoletoLineEvery = TimeSpan.Zero });

    private readonly PicPayBoletoStub picpay = new();
    private readonly AccountInMemory accounts = new();
    private readonly Signs signs = new();
    private readonly Clock clock = new();
    private readonly Lines log = new();
    private readonly PicPayBoletoTokens tokens;
    private readonly HttpClient http;
    private readonly PicPayBoletos boletos;
    private readonly IPaymentGateway gateway;

    public PicPayBoletosTests()
    {
        tokens = new PicPayBoletoTokens(Terms, clock);
        http = new HttpClient(picpay, false);
        boletos = new PicPayBoletos(accounts, new PicPayBoletoClient(http, tokens, Terms, log), new PicPayBoletoPress(Terms, clock), signs, Terms, clock);
        // with no account for the Pix and the card: the boletos need none of it
        gateway = new PicPaySiteGateway(new PicPayPaymentGateway(new NoCheckout(), null!, null!, signs, Terms, clock), boletos);
    }

    [Fact]
    public async Task A_boleto_is_issued_in_reais_under_the_order_s_own_id_and_comes_with_its_line()
    {
        var charge = await gateway.ChargeAsync(Order, default);

        var body = picpay.Calls.Single(call => call.Call == "POST bank-slips").Body!;
        Assert.Equal((981m, $"{Order.Id:N}-1", 30), ((decimal)body["value"]!, (string?)body["externalId"], (int)body["receiptLimitDays"]!));
        // five days after a Monday is a Saturday, which the banks count as the Monday after it
        Assert.Equal("2026-12-21", (string?)body["dueDate"]);
        // PicPay takes neither a dot in a name nor a document with its marks
        Assert.Equal(("Boa Safra S A", "98765432000198"), ((string?)body["client"]!["name"], (string?)body["client"]!["document"]));
        Assert.Equal($"SIPAT Online, plano Ouro, pedido {Order.Number}", (string?)body["description"]);

        Assert.Equal($"{Order.Id:N}-1.{picpay.Boletos.Keys.Single():N}", charge.Id);
        Assert.Equal(new BoletoSlip(PicPayBoletoStub.Line, new DateOnly(2026, 12, 21)), charge.Boleto);
        // thirty days after the due day, to the last minute of Brasília
        Assert.Equal((new DateTimeOffset(2027, 1, 21, 3, 0, 0, TimeSpan.Zero), new DateOnly(2027, 1, 20)), (charge.Until!.Value, charge.LastDay!.Value));
        Assert.Equal(1, picpay.SignIns);
        Assert.Null(signs.Last);
    }

    [Fact]
    public async Task An_answer_that_is_lost_does_not_issue_a_second_boleto()
    {
        picpay.LosesAnswer = true;
        var charge = await gateway.ChargeAsync(Order, default);
        picpay.LosesAnswer = false;

        Assert.Equal(charge, await gateway.ChargeAsync(Order, default));
        Assert.Single(picpay.Boletos);

        // another server, or this one started again: what PicPay keeps tells that the boleto is there
        Assert.Equal(charge, await Restarted().ChargeAsync(Order, default));
        Assert.Single(picpay.Boletos);
    }

    [Fact]
    public async Task A_boleto_whose_line_takes_a_while_is_waited_for_and_never_issued_again()
    {
        // the line comes a moment after the boleto
        picpay.LineComesAfter = 3;
        Assert.Equal(PicPayBoletoStub.Line, (await gateway.ChargeAsync(Order, default)).Boleto!.Line);

        // and this time it does not come while the buyer waits: the next click goes on waiting for the same boleto
        var next = Order with { Charge = new PaymentCharge($"{Order.Id:N}-1", null, null, null) };
        picpay.LineComesAfter = 1000;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(next, default));
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(next, default));
        await Assert.ThrowsAsync<PaymentGatewayException>(() => Restarted().ChargeAsync(next, default));
        picpay.LineComesAfter = 0;
        Assert.Equal(PicPayBoletoStub.Line, (await gateway.ChargeAsync(next, default)).Boleto!.Line);

        Assert.Equal(2, picpay.Boletos.Count);
    }

    [Fact]
    public async Task A_boleto_that_never_reached_its_order_is_taken_back_and_never_given_again()
    {
        picpay.LineComesAfter = 1000;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(Order, default));
        Assert.True(boletos.IsAsked(Order));
        picpay.Failure = HttpStatusCode.InternalServerError;
        Assert.False(await boletos.TakeBackAsync(Order));
        picpay.Failure = null;

        Assert.True(await boletos.TakeBackAsync(Order));
        Assert.True((bool?)picpay.Only["leaving"]);
        Assert.False(boletos.IsAsked(Order));

        // PicPay goes on listing it as waiting: the next one the buyer asks for is another
        var first = picpay.Boletos.Keys.Single();
        picpay.LineComesAfter = 0;
        Assert.DoesNotContain(first.ToString("N"), (await gateway.ChargeAsync(Order, default)).Id, StringComparison.Ordinal);
        Assert.Equal(2, picpay.Boletos.Count);
    }

    [Fact]
    public async Task A_boleto_with_its_line_is_its_order_s_and_loose_when_the_order_did_not_keep_it()
    {
        var charge = await gateway.ChargeAsync(Order, default);

        // its order is about to keep it, or has it: nobody else takes it back
        Assert.False(await boletos.TakeBackAsync(Order));
        clock.Now += TimeSpan.FromMinutes(2);
        Assert.True(await boletos.TakeBackAsync(Order with { Charge = charge }));
        Assert.Null(picpay.Only["leaving"]);

        // the order could not keep it, as when the database failed: it goes before a Pix
        Assert.True(await boletos.TakeBackAsync(Order));
        Assert.True((bool?)picpay.Only["leaving"]);
    }

    [Fact]
    public async Task An_order_that_was_paid_leaves_no_boleto_behind_but_the_one_that_paid_it()
    {
        var charge = await gateway.ChargeAsync(Order, default);

        Assert.True(await boletos.TakeBackAsync(Order, charge.Id));
        Assert.Null(picpay.Only["leaving"]);
        Assert.True(await boletos.TakeBackAsync(Order, $"{Order.Id:N}-1"));
        Assert.True((bool?)picpay.Only["leaving"]);
    }

    [Fact]
    public async Task A_boleto_its_order_took_back_holds_nobody()
    {
        await gateway.CancelAsync((await gateway.ChargeAsync(Order, default)).Id, default);
        Assert.False(boletos.IsAsked(Order));
        Assert.True(await boletos.TakeBackAsync(Order));
    }

    [Fact]
    public async Task A_loose_boleto_is_remembered_while_it_can_be_paid_and_holds_nobody_once_its_account_is_gone()
    {
        picpay.LineComesAfter = 1000;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(Order, default));
        picpay.Failure = HttpStatusCode.InternalServerError;
        clock.Now += TimeSpan.FromDays(30);
        Assert.False(await boletos.TakeBackAsync(Order));

        var account = accounts.Kept!;
        accounts.Kept = account with { ClientId = "outra-conta" };
        Assert.True(await boletos.TakeBackAsync(Order));
        accounts.Kept = null;
        Assert.True(await boletos.TakeBackAsync(Order));

        accounts.Kept = account;
        picpay.Failure = null;
        Assert.True(await boletos.TakeBackAsync(Order));
        Assert.True((bool?)picpay.Only["leaving"]);
    }

    [Fact]
    public async Task Only_a_boleto_known_to_be_there_holds_the_buyer_back()
    {
        // the answer was lost and PicPay does not say what came of it: the Pix goes on, and the boleto is asked about later
        (picpay.LosesAnswer, picpay.SearchFailure) = (true, HttpStatusCode.InternalServerError);
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(Order, default));
        Assert.True(await boletos.TakeBackAsync(Order));
        Assert.Null(picpay.Only["leaving"]);

        picpay.SearchFailure = null;
        Assert.True(await boletos.TakeBackAsync(Order with { Charge = new PaymentCharge($"{Order.Id:N}-1", null, null, "pix") }));
        Assert.True((bool?)picpay.Only["leaving"]);
    }

    [Fact]
    public async Task A_boleto_being_issued_at_this_moment_is_not_taken_back_from_who_asked_for_it()
    {
        var held = new TaskCompletionSource();
        picpay.Held = held.Task;
        var charge = gateway.ChargeAsync(Order, default);

        Assert.False(await boletos.TakeBackAsync(Order));
        held.SetResult();

        Assert.NotNull((await charge).Boleto);
        Assert.Null(picpay.Only["leaving"]);
    }

    [Fact]
    public async Task A_boleto_the_banks_refuse_before_its_line_gives_way_to_another_at_once()
    {
        picpay.IssuedAs = "REJECTED";
        picpay.LineComesAfter = 1000;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(Order, default));
        Assert.False(boletos.IsAsked(Order));

        (picpay.IssuedAs, picpay.LineComesAfter) = ("INITIAL", 0);
        Assert.NotNull((await gateway.ChargeAsync(Order, default)).Boleto);
        Assert.Equal(2, picpay.Boletos.Count);
    }

    [Fact]
    public async Task A_boleto_that_may_have_been_issued_is_asked_again_only_after_a_search_says_it_was_not()
    {
        // a first boleto leaves even when PicPay does not answer a search: nothing says that there is another
        picpay.SearchFailure = HttpStatusCode.InternalServerError;
        Assert.NotNull((await gateway.ChargeAsync(Order, default)).Boleto);

        // this one left and nobody knows what came of it: a second one would reach the company's bank too
        var next = Order with { Charge = new PaymentCharge($"{Order.Id:N}-1", null, null, null) };
        picpay.LosesAnswer = true;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(next, default));
        picpay.LosesAnswer = false;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(next, default));
        Assert.Equal(2, picpay.Boletos.Count);

        picpay.SearchFailure = null;
        Assert.NotNull((await gateway.ChargeAsync(next, default)).Boleto);
        Assert.Equal(2, picpay.Boletos.Count);
    }

    [Fact]
    public async Task A_buyer_who_leaves_while_the_boleto_is_issued_stops_nothing()
    {
        using var buyer = new CancellationTokenSource();
        var held = new TaskCompletionSource();
        picpay.Held = held.Task;

        var charge = gateway.ChargeAsync(Order, buyer.Token);
        await buyer.CancelAsync();
        held.SetResult();

        Assert.NotNull((await charge).Boleto);
        Assert.Equal(1, signs.Charged);
    }

    [Fact]
    public async Task Two_clicks_that_come_together_issue_one_boleto()
    {
        var held = new TaskCompletionSource();
        picpay.Held = held.Task;

        var first = gateway.ChargeAsync(Order, default);
        var second = gateway.ChargeAsync(Order, default);
        held.SetResult();

        Assert.Equal(await first, await second);
        Assert.Single(picpay.Boletos);
    }

    [Fact]
    public async Task A_boleto_that_cannot_be_issued_is_told_to_the_operation_and_may_be_asked_again()
    {
        picpay.Failure = HttpStatusCode.InternalServerError;
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(Order, default));
        Assert.Equal(PaymentFailure.Charge, signs.Last);

        picpay.Failure = null;
        Assert.NotNull((await gateway.ChargeAsync(Order, default)).Boleto);
    }

    [Theory]
    [InlineData("INITIAL", PaymentState.Waiting)]
    [InlineData("PENDING_PAYMENT", PaymentState.Waiting)]
    [InlineData("CHANGED", PaymentState.Waiting)]
    [InlineData("OVERDUE", PaymentState.Waiting)]
    [InlineData("SOMETHING_NEW", PaymentState.Waiting)]
    [InlineData("RECEIVED", PaymentState.Paid)]
    [InlineData("PAID", PaymentState.Paid)]
    [InlineData("REJECTED", PaymentState.Ended)]
    [InlineData("FAILED", PaymentState.Ended)]
    [InlineData("WRITTEN_OFF", PaymentState.Ended)]
    [InlineData("EXPIRED", PaymentState.Ended)]
    public async Task The_state_of_a_boleto_is_read_from_picpay(string status, PaymentState expected)
    {
        var id = (await gateway.ChargeAsync(Order, default)).Id;
        picpay.Only["status"] = status;

        Assert.Equal(new GatewayPayment(id, Order.Id, 981m, expected, PaymentMethod.Boleto), await gateway.FindAsync(id, default));
    }

    [Fact]
    public async Task A_boleto_of_something_else_is_not_the_site_s()
    {
        // the account issued it for another business, and somebody put an id together with the one of an order
        var other = picpay.Add("academia-do-bairro", "PAID");
        Assert.Null(await gateway.FindAsync($"{Order.Id:N}-1.{other:N}", default));
        Assert.Null(await gateway.FindAsync($"{Order.Id:N}-1.{Guid.NewGuid():N}", default));

        accounts.Kept = null;
        Assert.Null(await gateway.FindAsync($"{Order.Id:N}-1.{other:N}", default));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_paid_ones_are_read_page_by_page_and_only_the_site_s(bool ignoresPage)
    {
        picpay.PageSize = 2;
        picpay.IgnoresPage = ignoresPage;
        picpay.Add("academia-do-bairro", "PAID");
        var paid = new[] { picpay.Add($"{Order.Id:N}-1", "PAID"), picpay.Add($"{Order.Id:N}-2", "RECEIVED"), picpay.Add($"{Order.Id:N}-3", "PAID") };
        picpay.Add($"{Order.Id:N}-4", "PENDING_PAYMENT");

        var found = await boletos.PaidSinceAsync(new DateOnly(2026, 12, 7), default);

        // a list that always brings its first page ends the reading instead of going round for ever
        Assert.Equal(paid.Take(ignoresPage ? 1 : 3).Select((id, index) => $"{Order.Id:N}-{index + 1}.{id:N}"), found);
        Assert.Equal(2, picpay.Calls.Count(call => call.Call == "GET bank-slips"));
    }

    [Fact]
    public async Task Taking_back_a_boleto_that_is_already_leaving_is_no_failure()
    {
        var id = (await gateway.ChargeAsync(Order, default)).Id;

        await gateway.CancelAsync(id, default);
        await gateway.CancelAsync(id, default);

        // it goes on listed as waiting until the banks know of it
        Assert.Equal(PaymentState.Waiting, (await gateway.FindAsync(id, default))!.State);
        picpay.Only["status"] = "PAID";
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.CancelAsync(id, default));
    }

    [Fact]
    public async Task The_file_is_a_pdf_or_nothing()
    {
        var id = (await gateway.ChargeAsync(Order, default)).Id;
        Assert.Equal(picpay.File, await boletos.FileAsync(id, default));

        picpay.File = "<html>entrar</html>"u8.ToArray();
        Assert.Null(await boletos.FileAsync(id, default));
        picpay.File = null;
        Assert.Null(await boletos.FileAsync(id, default));
        Assert.Null(await boletos.FileAsync($"{Order.Id:N}-1", default));
    }

    [Fact]
    public async Task Only_the_account_s_own_secrets_open_it()
    {
        Assert.True(await boletos.AcceptsAsync(accounts.Kept!, default));
        Assert.False(await boletos.AcceptsAsync(accounts.Kept! with { ClientSecret = "outro" }, default));

        var id = (await gateway.ChargeAsync(Order, default)).Id;
        accounts.Kept = accounts.Kept! with { ClientSecret = "trocado no painel" };
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.FindAsync(id, default));
    }

    [Fact]
    public async Task A_token_that_stopped_is_asked_again_at_once_and_the_one_of_a_checkup_is_the_one_in_use()
    {
        var id = (await gateway.ChargeAsync(Order, default)).Id;
        picpay.DropToken();
        Assert.NotNull(await gateway.FindAsync(id, default));
        picpay.DropToken();
        Assert.NotNull((await gateway.ChargeAsync(Order with { Charge = new PaymentCharge($"{Order.Id:N}-1", null, null, null) }, default)).Boleto);
        Assert.Equal(2, picpay.Boletos.Count);

        // each round begins by signing in, and PicPay may take only the last token: the boleto it then asks about is found
        var before = picpay.SignIns;
        Assert.True(await boletos.AcceptsAsync(accounts.Kept!, default));
        Assert.NotNull(await gateway.FindAsync(id, default));
        Assert.Equal(before + 1, picpay.SignIns);
    }

    [Fact]
    public async Task The_site_takes_boletos_while_there_is_an_account_for_them()
    {
        var state = await gateway.StateAsync(default);
        Assert.Equal((true, false, true), (state.On, state.Pix, state.Boleto));

        accounts.Kept = null;
        Assert.False((await gateway.StateAsync(default)).On);
        await Assert.ThrowsAsync<PaymentGatewayException>(() => gateway.ChargeAsync(Order, default));
    }

    [Fact]
    public async Task The_log_says_what_was_refused_and_never_who_was_buying_nor_a_secret()
    {
        var id = (await gateway.ChargeAsync(Order, default)).Id;
        picpay.Boletos.Clear();
        Assert.Null(await gateway.FindAsync(id, default));
        await boletos.AcceptsAsync(accounts.Kept! with { ClientSecret = "outro-segredo" }, default);

        Assert.Contains(log.Written, line => line.Contains("GET /api/v1/bank-slip-platform/bank-slips/…/", StringComparison.Ordinal) && line.Contains("404", StringComparison.Ordinal));
        var written = string.Join('\n', log.Written);
        foreach (var secret in new[] { id[^32..], Guid.ParseExact(id[^32..], "N").ToString("D"), "98765432000198", "outro-segredo", PicPayBoletoStub.ClientSecret, "tok-" })
            Assert.DoesNotContain(secret, written, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        http.Dispose();
        tokens.Dispose();
        picpay.Dispose();
    }

    private IPaymentGateway Restarted() => new PicPaySiteGateway(new PicPayPaymentGateway(new NoCheckout(), null!, null!, signs, Terms, clock),
        new PicPayBoletos(accounts, new PicPayBoletoClient(http, tokens, Terms, log), new PicPayBoletoPress(Terms, clock), signs, Terms, clock));

    private sealed class Clock : TimeProvider
    {
        /// <summary>Monday, 14/12/2026, noon in Brasília.</summary>
        public static readonly DateTimeOffset Monday = new(2026, 12, 14, 15, 0, 0, TimeSpan.Zero);

        public DateTimeOffset Now { get; set; } = Monday;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Lines : ILogger<PicPayBoletoClient>
    {
        public List<string> Written { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Written.Add($"{formatter(state, exception)} {exception}");
    }

    private sealed class Signs : IBoletoPulse
    {
        public PaymentFailure? Last { get; private set; }

        public int Charged { get; private set; }

        public Task<PaymentPulse?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<PaymentPulse?>(null);

        public Task NoticedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task AnsweredAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task ChargedAsync(CancellationToken cancellationToken)
        {
            // as the database does: a request that was given up writes nothing
            cancellationToken.ThrowIfCancellationRequested();
            Charged++;
            return Task.CompletedTask;
        }

        public Task FailedAsync(PaymentFailure failure, CancellationToken cancellationToken)
        {
            Last = failure;
            return Task.CompletedTask;
        }
    }

    private sealed class AccountInMemory : IBoletoAccountStore
    {
        public BoletoAccount? Kept { get; set; } = new(PicPayBoletoStub.ClientId, PicPayBoletoStub.ClientSecret, 5, DateTimeOffset.UnixEpoch);

        public bool CanKeep => true;

        public Task<BoletoAccount?> FindAsync(CancellationToken cancellationToken) => Task.FromResult(Kept);

        public Task SaveAsync(BoletoAccount account, CancellationToken cancellationToken)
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

    /// <summary>The Pix and the card were never connected.</summary>
    private sealed class NoCheckout : IPaymentAccountStore
    {
        public bool CanKeep => true;

        public Task<PaymentAccount?> FindAsync(CancellationToken cancellationToken) => Task.FromResult<PaymentAccount?>(null);

        public Task SaveAsync(PaymentAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task SetCardAsync(CardTerms? card, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task RemoveAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
