using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Asks the gateway about the orders still waiting. PicPay does not say that it repeats a notice that failed: without this, a
/// buyer who paid and closed the page would wait for an e-mail that never comes. The answer is how many charges were asked about.
/// </summary>
public sealed class SettleWaitingOrders(IWaitingOrders waiting, IPaymentGateway gateway, IUseCase<SettlePaymentCommand, bool> settle, TimeProvider clock)
    : IUseCase<SettleWaitingOrdersCommand, int>
{
    public async Task<Result<int>> HandleAsync(SettleWaitingOrdersCommand command, CancellationToken cancellationToken)
    {
        if (!(await gateway.StateAsync(cancellationToken)).On) return Result<int>.Success(0);
        var asked = 0;
        foreach (var charge in await waiting.ChargesAsync(clock.GetUtcNow() - command.Window, command.Take, cancellationToken))
        {
            // a gateway that is away now will be away for the next one too: the rest waits for the next round
            if (!(await settle.HandleAsync(new SettlePaymentCommand(charge), cancellationToken)).IsSuccess) break;
            asked++;
        }

        return Result<int>.Success(asked);
    }
}
