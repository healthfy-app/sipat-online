using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// Turns each way to pay on or off and says in how many days a boleto falls due. It is for the next charges: the ones already
/// made can still be paid, and are still asked about.
/// </summary>
public sealed class SetPaymentWays(PaymentAccountDoor door, IPaymentAccountStore accounts, IPaymentPulse pulse)
    : IUseCase<SetPaymentWaysCommand, PaymentAccountView>
{
    public async Task<Result<PaymentAccountView>> HandleAsync(SetPaymentWaysCommand command, CancellationToken cancellationToken)
    {
        if (await door.RefusalAsync(command.Password, cancellationToken) is { } refusal) return Result<PaymentAccountView>.Failure(refusal);
        var ways = new PaymentWays(command.Pix, command.Boleto, command.Card, command.DueInDays);
        if (PaymentAccountErrors.Of(ways) is { } wrong) return Result<PaymentAccountView>.Failure(wrong);
        if (await accounts.FindAsync(cancellationToken) is not { } account) return Result<PaymentAccountView>.Failure(PaymentAccountErrors.NoAccount);

        await door.KeepAsync(token => accounts.SetWaysAsync(ways, token), PaymentAuditActions.WaysChanged, cancellationToken);
        return Result<PaymentAccountView>.Success(PaymentAccountView.Of(true, account with { Ways = ways }, await pulse.ReadAsync(cancellationToken)));
    }
}
