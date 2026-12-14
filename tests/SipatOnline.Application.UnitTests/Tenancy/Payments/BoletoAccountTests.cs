using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Payments;

/// <summary>The operation turns the boletos of the site on and off: with its password, with an account that answers, and on the record.</summary>
public sealed class BoletoAccountTests
{
    private const string Secret = "segredo-dos-boletos";

    private static readonly TurnBoletoOnCommand Good = new("cliente-dos-boletos-9f3a", Secret, 5, FakeOperatorPassword.Right);

    private readonly List<string> journal = [];
    private readonly FakeBoletoAccountStore accounts;
    private readonly FakeBoletoGateway gateway = new();
    private readonly FakeBoletoPulse pulse = new();
    private readonly SteppedClock clock = new(FinanceScene.Now);

    public BoletoAccountTests() => accounts = new FakeBoletoAccountStore(journal);

    [Fact]
    public async Task An_account_that_answers_is_kept_after_its_record_and_shows_only_the_end_of_its_id()
    {
        var view = (await TurnOn(Good)).Value;

        Assert.Equal((true, "9f3a", 5), (view.Connected, view.ClientIdEnd, view.DueInDays));
        Assert.Equal(["audit:payment.boleto.on", "saved"], journal);
        Assert.Equal((Secret, 5), (accounts.Kept!.ClientSecret, accounts.Kept.DueInDays));
        Assert.DoesNotContain(Secret, $"{Good} {accounts.Kept} {view}", StringComparison.Ordinal);
        Assert.DoesNotContain(FakeOperatorPassword.Right, Good.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task What_cannot_be_kept_is_refused_before_the_gateway_is_asked()
    {
        Refused.With(await TurnOn(Good with { Password = "outra" }), "payment.account.password", ErrorKind.Validation);
        Refused.With(await TurnOn(Good with { ClientSecret = " " }), "payment.boleto.invalid", ErrorKind.Validation);
        Refused.With(await TurnOn(Good with { ClientId = "com espaço no meio" }), "payment.boleto.invalid", ErrorKind.Validation);
        Refused.With(await TurnOn(Good with { DueInDays = 0 }), "payment.boleto.term", ErrorKind.Validation);
        Refused.With(await TurnOn(Good with { DueInDays = 31 }), "payment.boleto.term", ErrorKind.Validation);
        // only the days, with no account to change them in
        Refused.With(await TurnOn(new TurnBoletoOnCommand(null, null, 7, FakeOperatorPassword.Right)), "payment.boleto.invalid", ErrorKind.Validation);
        Refused.With(await TurnOn(Good, FakeCurrentActor.Administrator), "payment.account.forbidden", ErrorKind.Forbidden);

        Assert.Empty(gateway.Tried);
        Assert.Null(accounts.Kept);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task An_account_the_gateway_does_not_let_in_is_not_kept()
    {
        gateway.Accepts = false;
        Refused.With(await TurnOn(Good), "payment.boleto.refused", ErrorKind.Validation);
        gateway.Down = true;
        Refused.With(await TurnOn(Good), "order.gateway.down", ErrorKind.Unavailable);

        Assert.Null(accounts.Kept);
    }

    [Fact]
    public async Task The_days_change_alone_and_the_account_stays()
    {
        await TurnOn(Good);
        var connected = accounts.Kept!.ConnectedAt;
        clock.Now = clock.Now.AddDays(2);
        pulse.Kept = new PaymentPulse(null, clock.Now, null, null, connected);

        var view = (await TurnOn(new TurnBoletoOnCommand(null, " ", 10, FakeOperatorPassword.Right))).Value;

        Assert.Equal((10, "9f3a"), (view.DueInDays, view.ClientIdEnd));
        // what is known of the account goes on being known: it issued a boleto already
        Assert.Equal(pulse.Kept, view.Pulse);
        Assert.Equal((Secret, connected), (accounts.Kept.ClientSecret, accounts.Kept.ConnectedAt));
    }

    [Fact]
    public async Task Turned_off_the_account_goes_away_on_the_record()
    {
        await TurnOn(Good);
        journal.Clear();

        Refused.With(await TurnOff("outra"), "payment.account.password", ErrorKind.Validation);
        Assert.NotNull(accounts.Kept);
        Assert.False((await TurnOff(FakeOperatorPassword.Right)).Value.Connected);

        Assert.Equal(["audit:payment.boleto.off", "removed"], journal);
    }

    [Fact]
    public async Task The_check_says_what_the_gateway_answered_and_is_the_operation_s_alone()
    {
        await TurnOn(Good);

        Assert.True((await Check()).IsSuccess);
        gateway.Accepts = false;
        await Check();
        Assert.Equal(["answer", "answer", "Refused"], pulse.Signs);

        Refused.With(await Check(FakeCurrentActor.Administrator), "payment.account.forbidden", ErrorKind.Forbidden);
        Assert.Equal(3, pulse.Signs.Count);
    }

    private PaymentAccountDoor Door(FakeCurrentActor? actor) =>
        new(actor ?? FakeCurrentActor.Operator, new FakeTenantContext(null), new FakeOperatorPassword(), new FakeAuditTrail(journal), clock);

    private Task<Result<BoletoAccountView>> TurnOn(TurnBoletoOnCommand command, FakeCurrentActor? actor = null) =>
        new TurnBoletoOn(Door(actor), accounts, gateway, pulse, clock).HandleAsync(command, CancellationToken.None);

    private Task<Result<BoletoAccountView>> TurnOff(string password) =>
        new TurnBoletoOff(Door(null), accounts).HandleAsync(new TurnBoletoOffCommand(password), CancellationToken.None);

    private Task<Result<BoletoAccountView>> Check(FakeCurrentActor? actor = null) =>
        new CheckBoletoAccount(new GetBoletoAccount(actor ?? FakeCurrentActor.Operator, new FakeTenantContext(null), accounts, pulse),
            new BoletoCheckup(accounts, gateway, pulse)).HandleAsync(new CheckBoletoAccountCommand(), CancellationToken.None);
}
