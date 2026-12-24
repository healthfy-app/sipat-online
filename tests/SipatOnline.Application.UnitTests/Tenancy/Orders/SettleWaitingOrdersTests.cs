using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

public sealed class SettleWaitingOrdersTests
{
    private const string Broken = "quebrada";

    private readonly FakePaymentGateway gateway = new();
    private readonly FakePaymentAccountStore accounts = new([]) { Kept = new PaymentAccount("$aact_hmlg_1", "aviso", FinanceScene.Now, new PaymentWays(true, true, true, 5)) };
    private readonly List<string?> settled = [];

    [Fact]
    public async Task A_charge_the_gateway_cannot_read_does_not_hold_the_others_and_a_gateway_that_is_away_ends_the_round()
    {
        Assert.Equal(1, await Round(Broken, Broken, "pay_1", Broken, Broken, Broken, "pay_2"));
        Assert.Equal(["pay_1"], settled);

        // without an account there is nobody to ask
        accounts.Kept = null;
        Assert.Equal(0, await Round("pay_3"));
    }

    private async Task<int> Round(params string[] charges) =>
        (await new SettleWaitingOrders(new ChargesInMemory(charges), new Settling(settled),
                new PaymentCheckup(accounts, gateway, new FakePaymentPulse()), new FixedClock(FinanceScene.Now))
            .HandleAsync(new SettleWaitingOrdersCommand(TimeSpan.FromDays(2), 10), CancellationToken.None)).Value;

    private sealed class ChargesInMemory(string[] charges) : IWaitingOrders
    {
        public Task<IReadOnlyList<string>> ChargesAsync(DateTimeOffset since, int take, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>>(charges);

        public Task<IReadOnlyList<string>> BoletosAsync(DateTimeOffset since, int take, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The boletos have rounds of their own.");

        public Task<IReadOnlyList<string>> UnsettledAsync(IReadOnlyList<string> charges, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The boletos have rounds of their own.");
    }

    private sealed class Settling(List<string?> settled) : IUseCase<SettlePaymentCommand, bool>
    {
        public Task<Result<bool>> HandleAsync(SettlePaymentCommand command, CancellationToken cancellationToken)
        {
            if (command.ChargeId == Broken) return Task.FromResult(Result<bool>.Failure(SiteOrderErrors.GatewayDown));
            settled.Add(command.ChargeId);
            return Task.FromResult(Result<bool>.Success(true));
        }
    }
}
