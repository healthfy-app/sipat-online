using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Payments;

public sealed class PaymentAccountTests
{
    private static readonly ConnectPaymentAccountCommand Good = new(" cliente-1234 ", "segredo", "aviso", Test: true, FakeOperatorPassword.Right);

    private readonly List<string> journal = [];
    private readonly FakePaymentAccountStore accounts;
    private readonly FakePaymentGateway gateway = new();

    public PaymentAccountTests() => accounts = new FakePaymentAccountStore(journal);

    [Fact]
    public async Task The_operation_connects_and_disconnects_the_account_and_never_sees_a_secret_again()
    {
        var connected = await Connect(Good);

        Assert.Equal(new PaymentAccountView(true, true, true, "1234", FinanceScene.Now), connected.Value);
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
        Refused.With(await new GetPaymentAccount(actor, new FakeTenantContext(company), accounts).HandleAsync(new GetPaymentAccountQuery(), default),
            "payment.account.forbidden", ErrorKind.Forbidden);
        Assert.Empty(journal);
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

    private Task<Result<PaymentAccountView>> Connect(ConnectPaymentAccountCommand command, FakeCurrentActor? actor = null, Guid? company = null) =>
        new ConnectPaymentAccount(Door(actor, company), accounts, gateway, new FixedClock(FinanceScene.Now)).HandleAsync(command, default);

    private Task<Result<PaymentAccountView>> Disconnect(string password, FakeCurrentActor? actor = null, Guid? company = null) =>
        new DisconnectPaymentAccount(Door(actor, company), accounts).HandleAsync(new DisconnectPaymentAccountCommand(password), default);

    private PaymentAccountDoor Door(FakeCurrentActor? actor, Guid? company) =>
        new(actor ?? FakeCurrentActor.Operator, new FakeTenantContext(company), new FakeOperatorPassword(), new FakeAuditTrail(journal), new FixedClock(FinanceScene.Now));
}
