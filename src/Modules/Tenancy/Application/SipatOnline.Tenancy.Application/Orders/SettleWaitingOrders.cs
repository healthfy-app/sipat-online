using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Asks the gateway about the orders still waiting for a Pix or a card; the boletos have rounds of their own. A notice may be
/// lost, and the gateway stops sending them when too many fail: without this, a buyer who paid and closed the page would wait
/// for an e-mail that never comes. Each round starts by the account itself, so that the operation sees a gateway that stopped
/// before a buyer does. The answer is how many charges were asked about.
/// </summary>
public sealed class SettleWaitingOrders(IWaitingOrders waiting, IUseCase<SettlePaymentCommand, bool> settle,
    PaymentCheckup checkup, TimeProvider clock)
    : IUseCase<SettleWaitingOrdersCommand, int>
{
    /// <summary>One charge the gateway cannot read does not hold the others; this many in a row mean the gateway itself is away.</summary>
    private const int Patience = 3;

    public async Task<Result<int>> HandleAsync(SettleWaitingOrdersCommand command, CancellationToken cancellationToken)
    {
        if (!await checkup.RunAsync(cancellationToken)) return Result<int>.Success(0);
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
        return Result<int>.Success(asked);
    }
}
