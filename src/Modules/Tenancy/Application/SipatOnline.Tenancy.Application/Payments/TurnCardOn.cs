using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The site starts to take a card typed on it, or changes its terms. Nothing tries them at the gateway: only a card would,
/// and the server never has one. The screen says that the first purchase is what tells.
/// </summary>
public sealed class TurnCardOn(PaymentAccountDoor door, IPaymentAccountStore accounts, IPaymentPulse pulse)
    : IUseCase<TurnCardOnCommand, PaymentAccountView>
{
    public async Task<Result<PaymentAccountView>> HandleAsync(TurnCardOnCommand command, CancellationToken cancellationToken)
    {
        if (await door.RefusalAsync(command.Password, cancellationToken) is { } refusal) return Result<PaymentAccountView>.Failure(refusal);
        if (!accounts.CanKeep) return Result<PaymentAccountView>.Failure(PaymentAccountErrors.NoVault);
        if (CardTerms.Of(command.Merchant, command.Token, command.Installments) is not { } terms)
            return Result<PaymentAccountView>.Failure(PaymentAccountErrors.CardInvalid);
        if (await accounts.FindAsync(cancellationToken) is not { } account) return Result<PaymentAccountView>.Failure(PaymentAccountErrors.NoAccount);
        if (terms.Token == account.ClientSecret || terms.Token == account.NoticeToken || terms.Token == account.ClientId)
            return Result<PaymentAccountView>.Failure(PaymentAccountErrors.CardTokenIsSecret);

        await door.WriteAsync("payment.card.on", cancellationToken);
        await accounts.SetCardAsync(terms, cancellationToken);
        return Result<PaymentAccountView>.Success(PaymentAccountView.Of(true, account with { Card = terms }, await pulse.ReadAsync(cancellationToken)));
    }
}
