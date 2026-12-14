using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The site starts to issue boletos, or changes the account or the days they have to fall due. The credentials are tried at
/// the gateway before they are kept: the site never offers a boleto with an account that does not answer.
/// </summary>
public sealed class TurnBoletoOn(PaymentAccountDoor door, IBoletoAccountStore accounts, IBoletoGateway gateway, IBoletoPulse pulse, TimeProvider clock)
    : IUseCase<TurnBoletoOnCommand, BoletoAccountView>
{
    public async Task<Result<BoletoAccountView>> HandleAsync(TurnBoletoOnCommand command, CancellationToken cancellationToken)
    {
        if (await door.RefusalAsync(command.Password, cancellationToken) is { } refusal) return Result<BoletoAccountView>.Failure(refusal);
        if (!accounts.CanKeep) return Result<BoletoAccountView>.Failure(PaymentAccountErrors.NoVault);
        if (!BoletoAccount.IsTerm(command.DueInDays)) return Result<BoletoAccountView>.Failure(PaymentAccountErrors.BoletoTermInvalid);

        var account = await ReadAsync(command, cancellationToken);
        if (account is null) return Result<BoletoAccountView>.Failure(PaymentAccountErrors.BoletoInvalid);
        try
        {
            if (!await gateway.AcceptsAsync(account, cancellationToken)) return Result<BoletoAccountView>.Failure(PaymentAccountErrors.BoletoRefused);
        }
        catch (PaymentGatewayException)
        {
            return Result<BoletoAccountView>.Failure(SiteOrderErrors.GatewayDown);
        }

        await door.WriteAsync("payment.boleto.on", cancellationToken);
        await accounts.SaveAsync(account, cancellationToken);
        // with other days to fall due it is still the same account, and what is known of it stays
        await pulse.AnsweredAsync(cancellationToken);
        return Result<BoletoAccountView>.Success(BoletoAccountView.Of(true, account, await pulse.ReadAsync(cancellationToken)));
    }

    /// <summary>The account that was typed, or the one that is there with other days; null when neither is whole.</summary>
    private async Task<BoletoAccount?> ReadAsync(TurnBoletoOnCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.ClientId) && string.IsNullOrWhiteSpace(command.ClientSecret))
            return await accounts.FindAsync(cancellationToken) is { } kept ? kept with { DueInDays = command.DueInDays } : null;
        return PastedWord.Of(command.ClientId) is { } id && PastedWord.Of(command.ClientSecret) is { } secret
            ? new BoletoAccount(id, secret, command.DueInDays, clock.GetUtcNow())
            : null;
    }
}
