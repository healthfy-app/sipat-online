using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Asks the gateway about the boletos. Its documentation does not say what a notice of them carries, nor how to tell a true
/// one, so the server asks by itself: first whether the account is let in; then which ones were paid lately, because the
/// buyer may have paid one that another charge replaced, and one question tells them all; and last about the boleto of each
/// order that waits. The answer is how many boletos were asked about.
/// </summary>
public sealed class SettleWaitingBoletos(IWaitingOrders waiting, IBoletoGateway boletos, IUseCase<SettlePaymentCommand, bool> settle,
    BoletoCheckup checkup, TimeProvider clock)
    : IUseCase<SettleWaitingBoletosCommand, int>
{
    /// <summary>One boleto the gateway cannot read does not hold the others; this many in a row mean the gateway itself is away.</summary>
    private const int Patience = 3;

    public async Task<Result<int>> HandleAsync(SettleWaitingBoletosCommand command, CancellationToken cancellationToken)
    {
        if (!await checkup.RunAsync(cancellationToken)) return Result<int>.Success(0);

        var since = clock.GetUtcNow() - command.Window;
        var asked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var charge in await PaidAsync(since, cancellationToken))
        {
            if (asked.Add(charge)) await settle.HandleAsync(new SettlePaymentCommand(charge), cancellationToken);
        }

        var failed = 0;
        foreach (var charge in await waiting.BoletosAsync(since, command.Take, cancellationToken))
        {
            if (!asked.Add(charge)) continue;
            if ((await settle.HandleAsync(new SettlePaymentCommand(charge), cancellationToken)).IsSuccess) failed = 0;
            else if (++failed == Patience) break;
        }

        return Result<int>.Success(asked.Count);
    }

    /// <summary>The boletos paid since then that no order knows of.</summary>
    private async Task<IReadOnlyList<string>> PaidAsync(DateTimeOffset since, CancellationToken cancellationToken)
    {
        try
        {
            var paid = await boletos.PaidSinceAsync(DateOnly.FromDateTime(since.ToOffset(Brasilia.Offset).DateTime), cancellationToken);
            return await waiting.UnsettledAsync(paid, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            // the gateway's client logs it, and the next round asks again
            return [];
        }
    }
}
