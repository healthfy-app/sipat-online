using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>Asks the gateway whether the account of the boletos is still let in, and keeps what it said. Nothing is issued.</summary>
public sealed class BoletoCheckup(IBoletoAccountStore accounts, IBoletoGateway gateway, IBoletoPulse pulse)
{
    /// <summary>Whether there is an account and the gateway lets it in now.</summary>
    public async Task<bool> RunAsync(CancellationToken cancellationToken)
    {
        if (await accounts.FindAsync(cancellationToken) is not { } account) return false;
        try
        {
            if (await gateway.AcceptsAsync(account, cancellationToken))
            {
                await pulse.AnsweredAsync(cancellationToken);
                return true;
            }

            await pulse.FailedAsync(PaymentFailure.Refused, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            await pulse.FailedAsync(PaymentFailure.Silent, cancellationToken);
        }

        return false;
    }
}
