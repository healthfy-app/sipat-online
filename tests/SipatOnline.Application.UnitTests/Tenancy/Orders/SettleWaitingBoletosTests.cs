using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>One round over the boletos: the ones that wait, and the ones that were paid and no order knows of.</summary>
public sealed class SettleWaitingBoletosTests
{
    private const string Broken = "quebrado";

    private readonly FakeBoletoGateway gateway = new();
    private readonly FakePaymentGateway account = new();
    private readonly FakePaymentAccountStore accounts = new([]) { Kept = new PaymentAccount("$aact_hmlg_1", "aviso", FinanceScene.Now, new PaymentWays(true, true, true, 5)) };
    private readonly FakePaymentPulse pulse = new();
    private readonly List<string?> settled = [];

    [Fact]
    public async Task The_ones_that_wait_and_the_ones_paid_elsewhere_are_asked_about_once_each()
    {
        gateway.Paid = ["a", "trocado", "conhecido"];

        Assert.Equal(3, await Round("a", "b"));

        Assert.Equal(["a", "trocado", "b"], settled);
        Assert.Equal(["answer"], pulse.Signs);
    }

    [Fact]
    public async Task One_the_gateway_cannot_read_does_not_hold_the_others_nor_the_paid_ones_and_a_gateway_that_is_away_ends_the_round()
    {
        gateway.Paid = ["trocado"];

        await Round(Broken + 1, Broken + 2, "a", Broken + 3, Broken + 4, Broken + 5, "b");

        Assert.Equal(["trocado", "a"], settled);
    }

    [Fact]
    public async Task Without_an_account_or_with_one_the_gateway_refuses_nothing_is_asked()
    {
        account.Accepts = false;
        Assert.Equal(0, await Round("a"));
        Assert.Equal(["Refused"], pulse.Signs);

        account.Down = true;
        Assert.Equal(0, await Round("a"));
        Assert.Equal(["Refused", "Silent"], pulse.Signs);

        accounts.Kept = null;
        Assert.Equal(0, await Round("a"));
        Assert.Equal(2, pulse.Signs.Count);
        Assert.Empty(settled);
    }

    private async Task<int> Round(params string[] waiting) =>
        (await new SettleWaitingBoletos(new BoletosInMemory(waiting), gateway, new Settling(settled), new PaymentCheckup(accounts, account, pulse),
                new FixedClock(FinanceScene.Now))
            .HandleAsync(new SettleWaitingBoletosCommand(TimeSpan.FromDays(7), 10), CancellationToken.None)).Value;

    private sealed class BoletosInMemory(string[] waiting) : IWaitingOrders
    {
        public Task<IReadOnlyList<string>> ChargesAsync(DateTimeOffset since, int take, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The Pix and the cards have rounds of their own.");

        public Task<IReadOnlyList<string>> BoletosAsync(DateTimeOffset since, int take, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>>(waiting);

        public Task<IReadOnlyList<string>> UnsettledAsync(IReadOnlyList<string> charges, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>>([.. charges.Where(charge => charge != "conhecido")]);
    }

    private sealed class Settling(List<string?> settled) : IUseCase<SettlePaymentCommand, bool>
    {
        public Task<Result<bool>> HandleAsync(SettlePaymentCommand command, CancellationToken cancellationToken)
        {
            if (command.ChargeId!.StartsWith(Broken, StringComparison.Ordinal)) return Task.FromResult(Result<bool>.Failure(SiteOrderErrors.GatewayDown));
            settled.Add(command.ChargeId);
            return Task.FromResult(Result<bool>.Success(true));
        }
    }
}
