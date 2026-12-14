using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Asks the gateway about the orders still waiting for a Pix or a card; the boletos have rounds of their own. PicPay does not say that it repeats a notice that failed: without this, a
/// buyer who paid and closed the page would wait for an e-mail that never comes. Each round also checks the
/// account itself, so that the operation sees a gateway that stopped before a buyer does. The answer is how many charges were asked about.
/// </summary>
public sealed class SettleWaitingOrders(IWaitingOrders waiting, IPaymentGateway gateway, IUseCase<SettlePaymentCommand, bool> settle,
    PaymentCheckup checkup, TimeProvider clock)
    : IUseCase<SettleWaitingOrdersCommand, int>
{
    /// <summary>One charge the gateway cannot read does not hold the others; this many in a row mean the gateway itself is away.</summary>
    private const int Patience = 3;

    public async Task<Result<int>> HandleAsync(SettleWaitingOrdersCommand command, CancellationToken cancellationToken)
    {
        if (!(await gateway.StateAsync(cancellationToken)).Pix) return Result<int>.Success(0);
        var asked = 0;
        var failed = 0;
        foreach (var charge in await waiting.ChargesAsync(clock.GetUtcNow() - command.Window, command.Take, cancellationToken))
        {
            if ((await settle.HandleAsync(new SettlePaymentCommand(charge), cancellationToken)).IsSuccess)
            {
                asked++;
                failed = 0;
            }
            else if (++failed == Patience)
            {
                break;
            }
        }

        await checkup.RunAsync(cancellationToken);
        return Result<int>.Success(asked);
    }
}
