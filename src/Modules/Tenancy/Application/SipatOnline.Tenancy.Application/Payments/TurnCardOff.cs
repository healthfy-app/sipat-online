using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The site goes back to charging by Pix alone. An order that was waiting for a card is paid by Pix on its own page.</summary>
public sealed class TurnCardOff(PaymentAccountDoor door, IPaymentAccountStore accounts, IPaymentPulse pulse)
    : IUseCase<TurnCardOffCommand, PaymentAccountView>
{
    public async Task<Result<PaymentAccountView>> HandleAsync(TurnCardOffCommand command, CancellationToken cancellationToken)
    {
        if (await door.RefusalAsync(command.Password, cancellationToken) is { } refusal) return Result<PaymentAccountView>.Failure(refusal);
        if (await accounts.FindAsync(cancellationToken) is not { } account)
            return Result<PaymentAccountView>.Success(PaymentAccountView.Of(accounts.CanKeep, null));

        await door.WriteAsync("payment.card.off", cancellationToken);
        await accounts.SetCardAsync(null, cancellationToken);
        return Result<PaymentAccountView>.Success(PaymentAccountView.Of(true, account with { Card = null }, await pulse.ReadAsync(cancellationToken)));
    }
}
