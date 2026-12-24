using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>Asks the gateway whether the account is still let in, and keeps what it said. Nothing is charged.</summary>
public sealed class PaymentCheckup(IPaymentAccountStore accounts, IPaymentGateway gateway, IPaymentPulse pulse)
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
