using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders.Boletos;

/// <summary>
/// Asks the gateway about the boletos, at a slower pace than the rest: first whether the account is let in; then which charges
/// of the site were paid lately, because the buyer may have paid one that another replaced, and one question tells them all;
/// and last about the boleto of each order that waits. The answer is how many charges were asked about.
/// </summary>
public sealed class SettleWaitingBoletos(IWaitingOrders waiting, IBoletoGateway boletos, IUseCase<SettlePaymentCommand, bool> settle,
    PaymentCheckup checkup, TimeProvider clock)
    : IUseCase<SettleWaitingBoletosCommand, int>
{
    public async Task<Result<int>> HandleAsync(SettleWaitingBoletosCommand command, CancellationToken cancellationToken)
    {
        if (!await checkup.RunAsync(cancellationToken)) return Result<int>.Success(0);

        var since = clock.GetUtcNow() - command.Window;
        var asked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var charge in await PaidAsync(since, cancellationToken))
        {
            if (asked.Add(charge)) await settle.HandleAsync(new SettlePaymentCommand(charge), cancellationToken);
        }

        var patience = new GatewayPatience();
        foreach (var charge in await waiting.BoletosAsync(since, command.Take, cancellationToken))
        {
            if (!asked.Add(charge)) continue;
            if (!patience.GoesOnAfter((await settle.HandleAsync(new SettlePaymentCommand(charge), cancellationToken)).IsSuccess)) break;
        }

        return Result<int>.Success(asked.Count);
    }

    /// <summary>The charges paid since then that no order knows of.</summary>
    private async Task<IReadOnlyList<string>> PaidAsync(DateTimeOffset since, CancellationToken cancellationToken)
    {
        try
        {
            var paid = await boletos.PaidSinceAsync(Brasilia.DateOf(since), cancellationToken);
            return await waiting.UnsettledAsync(paid, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            // the gateway's client logs it, and the next round asks again
            return [];
        }
    }
}
