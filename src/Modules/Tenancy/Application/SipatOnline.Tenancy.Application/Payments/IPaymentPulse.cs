using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>Where the signs of the account in use are kept; they go away with it, and with no account nothing is kept.</summary>
public interface IPaymentPulse
{
    Task<PaymentPulse?> ReadAsync(CancellationToken cancellationToken);

    /// <summary>The gateway sent a notice with the secret agreed with it.</summary>
    Task NoticedAsync(CancellationToken cancellationToken);

    Task AnsweredAsync(CancellationToken cancellationToken);

    /// <summary>The gateway made a charge for a buyer, which is an answer too.</summary>
    Task ChargedAsync(CancellationToken cancellationToken);

    Task FailedAsync(PaymentFailure failure, CancellationToken cancellationToken);
}
