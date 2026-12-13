using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Payments;

public sealed class PaymentAccountTests
{
    private static readonly ConnectPaymentAccountCommand Good = new(" cliente-1234 ", "segredo", "aviso", Test: true, FakeOperatorPassword.Right);

    private static readonly TurnCardOnCommand Card = new("98.765.432/0001-98", " tok-do-checkout-9f3a ", 3, FakeOperatorPassword.Right);

    private readonly List<string> journal = [];
    private readonly FakePaymentAccountStore accounts;
    private readonly FakePaymentGateway gateway = new();
    private readonly FakePaymentPulse pulse = new();

    public PaymentAccountTests() => accounts = new FakePaymentAccountStore(journal);

    [Fact]
    public async Task The_operation_connects_and_disconnects_the_account_and_never_sees_a_secret_again()
    {
        var connected = await Connect(Good);

        Assert.Equal(new PaymentAccountView(true, true, true, "1234", FinanceScene.Now, new PaymentPulse(null, FinanceScene.Now, null, null)), connected.Value);
        Assert.Equal("cliente-1234", accounts.Kept!.ClientId);
        Assert.DoesNotContain("segredo", $"{Good} {accounts.Kept} {connected.Value}", StringComparison.Ordinal);

        Assert.False((await Disconnect(FakeOperatorPassword.Right)).Value.Connected);
        Assert.Equal(["audit:payment.account.connected_test", "saved", "audit:payment.account.disconnected", "removed"], journal);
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
        Refused.With(await Connect(Good with { NoticeToken = " " }), "payment.account.invalid", ErrorKind.Validation);
        Refused.With(await Connect(Good with { ClientSecret = "com espaço" }), "payment.account.invalid", ErrorKind.Validation);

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

        var now = FinanceScene.Now;
        Assert.True(new PaymentPulse(null, now, now.AddMinutes(1), PaymentFailure.Silent).IsFailing);
        Assert.False(new PaymentPulse(null, now.AddMinutes(1), now, PaymentFailure.Silent).IsFailing);
        // the credentials are fine and the Pix was not made: only a Pix that is made ends it
        Assert.Equal(PaymentFailure.Charge, new PaymentPulse(null, now.AddMinutes(2), now.AddMinutes(1), PaymentFailure.Silent, null, now).Trouble);
        Assert.Equal(PaymentFailure.Silent, new PaymentPulse(null, now, now.AddMinutes(1), PaymentFailure.Silent, null, now).Trouble);
        Assert.False(new PaymentPulse(null, now.AddMinutes(1), null, null, now.AddMinutes(1), now).IsFailing);
    }

    [Fact]
    public async Task The_card_goes_on_and_off_with_the_password_and_each_change_is_recorded()
    {
        await Connect(Good);
        journal.Clear();

        var on = await TurnOn(Card);

        Assert.Equal(new CardTermsView("98765432000198", "9f3a", 3), on.Value.Card);
        Assert.Equal(new CardTerms("98765432000198", "tok-do-checkout-9f3a", 3), accounts.Kept!.Card);
        // the token travels to every buyer's browser, and still the operation's screen shows only its end
        Assert.DoesNotContain("tok-do-checkout", $"{Card} {on.Value} {accounts.Kept}", StringComparison.Ordinal);

        Assert.Null((await TurnOff(FakeOperatorPassword.Right)).Value.Card);
        Assert.Null(accounts.Kept.Card);
        Assert.Equal(["audit:payment.card.on", "card on", "audit:payment.card.off", "card off"], journal);
    }

    [Fact]
    public async Task The_card_is_not_touched_by_who_may_not_nor_with_terms_out_of_form()
    {
        Refused.With(await TurnOn(Card), "payment.card.no_account", ErrorKind.Conflict);
        await Connect(Good);
        journal.Clear();

        Refused.With(await TurnOn(Card with { Password = "outra" }), "payment.account.password", ErrorKind.Validation);
        Refused.With(await TurnOff("outra"), "payment.account.password", ErrorKind.Validation);
        Refused.With(await TurnOn(Card, FakeCurrentActor.Administrator), "payment.account.forbidden", ErrorKind.Forbidden);
        Refused.With(await TurnOff(FakeOperatorPassword.Right, FakeCurrentActor.Operator, Guid.NewGuid()), "payment.account.forbidden", ErrorKind.Forbidden);
        Refused.With(await TurnOn(Card with { Merchant = "98.765.432/0001-99" }), "payment.card.invalid", ErrorKind.Validation);
        Refused.With(await TurnOn(Card with { Token = "com espaço" }), "payment.card.invalid", ErrorKind.Validation);
        Refused.With(await TurnOn(Card with { Installments = 0 }), "payment.card.invalid", ErrorKind.Validation);
        Refused.With(await TurnOn(Card with { Installments = 13 }), "payment.card.invalid", ErrorKind.Validation);
        // the token of the card is published: neither secret of the account may take its place
        Refused.With(await TurnOn(Card with { Token = "segredo" }), "payment.card.secret", ErrorKind.Validation);
        Refused.With(await TurnOn(Card with { Token = "aviso" }), "payment.card.secret", ErrorKind.Validation);
        accounts.CanKeep = false;
        Refused.With(await TurnOn(Card), "payment.account.no_vault", ErrorKind.Unavailable);
        Assert.Empty(journal);
        Assert.Null(accounts.Kept!.Card);
    }

    [Fact]
    public async Task The_same_account_typed_again_keeps_the_card_and_another_one_starts_without_it()
    {
        await Connect(Good);
        await TurnOn(Card);

        // a new secret of the same account
        await Connect(Good with { ClientSecret = "segredo-novo" });
        Assert.NotNull(accounts.Kept!.Card);

        // the same id in the other environment is another account, and so is another id
        await Connect(Good with { Test = false });
        Assert.Null(accounts.Kept.Card);
        await TurnOn(Card);
        await Connect(Good with { ClientId = "cliente-5678", Test = false });
        Assert.Null(accounts.Kept.Card);
    }

    private GetPaymentAccount Reader(FakeCurrentActor actor, Guid? company) => new(actor, new FakeTenantContext(company), accounts, pulse);

    private Task<Result<PaymentAccountView>> TurnOn(TurnCardOnCommand command, FakeCurrentActor? actor = null, Guid? company = null) =>
        new TurnCardOn(Door(actor, company), accounts, pulse).HandleAsync(command, default);

    private Task<Result<PaymentAccountView>> TurnOff(string password, FakeCurrentActor? actor = null, Guid? company = null) =>
        new TurnCardOff(Door(actor, company), accounts, pulse).HandleAsync(new TurnCardOffCommand(password), default);

    private Task<Result<PaymentAccountView>> Check(FakeCurrentActor actor, Guid? company) =>
        new CheckPaymentAccount(Reader(actor, company), new PaymentCheckup(accounts, gateway, pulse)).HandleAsync(new CheckPaymentAccountCommand(), default);

    private Task<Result<PaymentAccountView>> Connect(ConnectPaymentAccountCommand command, FakeCurrentActor? actor = null, Guid? company = null) =>
        new ConnectPaymentAccount(Door(actor, company), accounts, gateway, new FixedClock(FinanceScene.Now)).HandleAsync(command, default);

    private Task<Result<PaymentAccountView>> Disconnect(string password, FakeCurrentActor? actor = null, Guid? company = null) =>
        new DisconnectPaymentAccount(Door(actor, company), accounts).HandleAsync(new DisconnectPaymentAccountCommand(password), default);

    private PaymentAccountDoor Door(FakeCurrentActor? actor, Guid? company) =>
        new(actor ?? FakeCurrentActor.Operator, new FakeTenantContext(company), new FakeOperatorPassword(), new FakeAuditTrail(journal), new FixedClock(FinanceScene.Now));
}
