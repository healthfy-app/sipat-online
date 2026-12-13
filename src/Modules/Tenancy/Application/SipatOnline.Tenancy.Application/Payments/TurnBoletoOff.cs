using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The site goes back to charging without boletos, and the credentials go away. The ones already issued can still be paid, but
/// the server has nobody to ask about them any more: the operation says by hand which were paid.
/// </summary>
public sealed class TurnBoletoOff(PaymentAccountDoor door, IBoletoAccountStore accounts) : IUseCase<TurnBoletoOffCommand, BoletoAccountView>
{
    public async Task<Result<BoletoAccountView>> HandleAsync(TurnBoletoOffCommand command, CancellationToken cancellationToken)
    {
        if (await door.RefusalAsync(command.Password, cancellationToken) is { } refusal) return Result<BoletoAccountView>.Failure(refusal);
        await door.WriteAsync("payment.boleto.off", cancellationToken);
        await accounts.RemoveAsync(cancellationToken);
        return Result<BoletoAccountView>.Success(BoletoAccountView.Of(accounts.CanKeep, null));
    }
}
