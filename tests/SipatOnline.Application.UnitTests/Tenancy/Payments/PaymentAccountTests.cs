using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Payments;

public sealed class PaymentAccountTests
{
    private const string Key = "$aact_hmlg_000segredo1234";

    private static readonly ConnectPaymentAccountCommand Good = new($" {Key} ", Pix: true, Boleto: true, Card: false, DueInDays: 5, FakeOperatorPassword.Right);

    private readonly List<string> journal = [];
    private readonly FakePaymentAccountStore accounts;
    private readonly FakePaymentGateway gateway = new();
    private readonly FakePaymentPulse pulse = new();
    private readonly FakePaymentAccountDesk desk;

    public PaymentAccountTests() => (accounts, desk) = (new FakePaymentAccountStore(journal), new FakePaymentAccountDesk(journal));

    [Fact]
    public async Task The_operation_connects_and_disconnects_the_account_and_never_sees_a_secret_again()
    {
        var connected = await Connect(Good);

        Assert.Equal(new PaymentAccountView(true, true, true, "1234", FinanceScene.Now, new PaymentWays(true, true, false, 5),
            new PaymentPulse(null, FinanceScene.Now, null, null), desk.Standing), connected.Value);
        Assert.Equal(Key, accounts.Kept!.ApiKey);
        // Asaas takes a token of 32 to 255 characters
        Assert.InRange(accounts.Kept.NoticeToken.Length, 32, 255);
        var said = $"{Good} {accounts.Kept} {connected.Value}";
        Assert.DoesNotContain("segredo", said, StringComparison.Ordinal);
        Assert.DoesNotContain(accounts.Kept.NoticeToken, said, StringComparison.Ordinal);

        Assert.False((await Disconnect(FakeOperatorPassword.Right)).Value.Connected);
        Assert.Equal(["begin", "saved", "audit:payment.account.connected_test", "commit", "prepared new",
            "begin", "removed", "audit:payment.account.disconnected", "commit", "left"], journal);
    }

    [Fact]
    public async Task Another_key_takes_the_notices_off_the_account_there_was_even_if_the_page_is_closed_midway()
    {
        await Connect(Good);
        journal.Clear();
        using var page = new CancellationTokenSource();
        accounts.Changed = page.Cancel;

        Assert.True((await Connect(Good, page: page.Token)).IsSuccess);
        Assert.Equal(["begin", "saved", "audit:payment.account.connected_test", "commit", "left", "prepared new"], journal);

        journal.Clear();
        Assert.True((await Disconnect(FakeOperatorPassword.Right, page: page.Token)).IsSuccess);
        Assert.Equal(["begin", "removed", "audit:payment.account.disconnected", "commit", "left"], journal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task No_one_else_reaches_the_account(bool operatorInsideTheCompany)
    {
        var (actor, company) = operatorInsideTheCompany ? (FakeCurrentActor.Operator, (Guid?)Guid.NewGuid()) : (FakeCurrentActor.Administrator, null);

        Refused.With(await Connect(Good, actor, company), "payment.account.forbidden", ErrorKind.Forbidden);
        Refused.With(await Disconnect(FakeOperatorPassword.Right, actor, company), "payment.account.forbidden", ErrorKind.Forbidden);
        Refused.With(await Reader(actor, company).HandleAsync(new GetPaymentAccountQuery(), default), "payment.account.forbidden", ErrorKind.Forbidden);
        Refused.With(await Check(actor, company), "payment.account.forbidden", ErrorKind.Forbidden);
        Assert.Empty(journal);
        Assert.Empty(pulse.Signs);
    }

    [Fact]
    public async Task Nothing_is_kept_when_it_is_refused()
    {
        Refused.With(await Connect(Good with { Password = "outra" }), "payment.account.password", ErrorKind.Validation);
        Refused.With(await Disconnect("outra"), "payment.account.password", ErrorKind.Validation);
        Refused.With(await Connect(Good with { ApiKey = " " }), "payment.account.invalid", ErrorKind.Validation);
        Refused.With(await Connect(Good with { ApiKey = "$aact_hmlg_com espaço" }), "payment.account.invalid", ErrorKind.Validation);
        Refused.With(await Connect(Good with { ApiKey = "outra-coisa-copiada-por-engano" }), "payment.account.invalid", ErrorKind.Validation);
        Refused.With(await Connect(Good with { Pix = false, Boleto = false }), "payment.ways.none", ErrorKind.Validation);
        Refused.With(await Connect(Good with { DueInDays = 31 }), "payment.ways.term", ErrorKind.Validation);

        gateway.Accepts = false;
        Refused.With(await Connect(Good), "payment.account.refused", ErrorKind.Validation);
        gateway.Down = true;
        Refused.With(await Connect(Good), "order.gateway.down", ErrorKind.Unavailable);
        accounts.CanKeep = false;
        Refused.With(await Connect(Good), "payment.account.no_vault", ErrorKind.Unavailable);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task A_check_keeps_what_the_gateway_said_and_a_failure_counts_until_it_answers_again()
    {
        await Check(FakeCurrentActor.Operator, null);
        Assert.Empty(pulse.Signs);

        await Connect(Good);
        await Check(FakeCurrentActor.Operator, null);
        gateway.Accepts = false;
        await Check(FakeCurrentActor.Operator, null);
        gateway.Down = true;
        await Check(FakeCurrentActor.Operator, null);
        Assert.Equal(["answer", "Refused", "Silent"], pulse.Signs);
        // only an account that is let in is looked at and set up
        Assert.Single(journal, "prepared");

        var now = FinanceScene.Now;
        Assert.True(new PaymentPulse(null, now, now.AddMinutes(1), PaymentFailure.Silent).IsFailing);
        Assert.False(new PaymentPulse(null, now.AddMinutes(1), now, PaymentFailure.Silent).IsFailing);
        // the credentials are fine and the Pix was not made: only a Pix that is made ends it
        Assert.Equal(PaymentFailure.Charge, new PaymentPulse(null, now.AddMinutes(2), now.AddMinutes(1), PaymentFailure.Silent, null, now).Trouble);
        Assert.Equal(PaymentFailure.Silent, new PaymentPulse(null, now, now.AddMinutes(1), PaymentFailure.Silent, null, now).Trouble);
        Assert.False(new PaymentPulse(null, now.AddMinutes(1), null, null, now.AddMinutes(1), now).IsFailing);
    }

    [Fact]
    public async Task The_ways_to_pay_change_with_the_password_and_the_change_is_recorded()
    {
        var ways = new SetPaymentWaysCommand(Pix: true, Boleto: false, Card: true, DueInDays: 3, FakeOperatorPassword.Right);
        Refused.With(await Set(ways), "payment.account.none", ErrorKind.Conflict);
        await Connect(Good);
        journal.Clear();

        Refused.With(await Set(ways with { Password = "outra" }), "payment.account.password", ErrorKind.Validation);
        Refused.With(await Set(ways, FakeCurrentActor.Administrator), "payment.account.forbidden", ErrorKind.Forbidden);
        Refused.With(await Set(ways with { Pix = false, Card = false }), "payment.ways.none", ErrorKind.Validation);
        Refused.With(await Set(ways with { DueInDays = 0 }), "payment.ways.term", ErrorKind.Validation);
        Assert.Empty(journal);

        Assert.Equal(new PaymentWays(true, false, true, 3), (await Set(ways)).Value.Ways);
        Assert.Equal((Key, new PaymentWays(true, false, true, 3)), (accounts.Kept!.ApiKey, accounts.Kept.Ways));
        Assert.Equal(["begin", "ways", "audit:payment.account.ways", "commit"], journal);
    }

    [Fact]
    public async Task The_key_itself_says_whether_the_money_is_real()
    {
        Assert.True((await Connect(Good)).Value.Test);
        Assert.False((await Connect(Good with { ApiKey = "$aact_prod_000segredo5678" })).Value.Test);
        Assert.Contains("audit:payment.account.connected", journal);
    }

    private GetPaymentAccount Reader(FakeCurrentActor actor, Guid? company) => new(actor, new FakeTenantContext(company), accounts, pulse);

    private Task<Result<PaymentAccountView>> Set(SetPaymentWaysCommand command, FakeCurrentActor? actor = null) =>
        new SetPaymentWays(Door(actor, null), accounts, pulse).HandleAsync(command, default);

    private Task<Result<PaymentAccountView>> Check(FakeCurrentActor actor, Guid? company) =>
        new CheckPaymentAccount(Reader(actor, company), new PaymentCheckup(accounts, gateway, pulse), accounts, desk).HandleAsync(new CheckPaymentAccountCommand(), default);

    private Task<Result<PaymentAccountView>> Connect(ConnectPaymentAccountCommand command, FakeCurrentActor? actor = null, Guid? company = null,
        CancellationToken page = default) =>
        new ConnectPaymentAccount(Door(actor, company), accounts, gateway, desk, new FixedClock(FinanceScene.Now)).HandleAsync(command, page);

    private Task<Result<PaymentAccountView>> Disconnect(string password, FakeCurrentActor? actor = null, Guid? company = null, CancellationToken page = default) =>
        new DisconnectPaymentAccount(Door(actor, company), accounts, desk).HandleAsync(new DisconnectPaymentAccountCommand(password), page);

    private PaymentAccountDoor Door(FakeCurrentActor? actor, Guid? company)
    {
        var (asking, context) = (actor ?? FakeCurrentActor.Operator, new FakeTenantContext(company));
        return new(new OperationDesk(asking, context, new AuditedChange(new FakeUnitOfWork(journal), new FakeAuditTrail(journal)),
            new AuditLines(asking, context, new FixedClock(FinanceScene.Now))), asking, new FakeOperatorPassword());
    }
}
