namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>Who charges for SIPAT Online. Each call that the gateway does not answer throws <see cref="PaymentGatewayException"/>.</summary>
public interface IPaymentGateway
{
    /// <summary>Whether there is an account to charge with; without one the site sells by quote and by WhatsApp.</summary>
    bool IsOn { get; }

    /// <summary>Whether it is the gateway's test environment, where no money moves.</summary>
    bool IsTest { get; }

    Task<PaymentCharge> ChargeAsync(SiteOrder order, CancellationToken cancellationToken);

    /// <summary>The payment, or null when the gateway does not know it.</summary>
    Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken);

    /// <summary>Takes back a charge nobody paid, so that it cannot be paid any more.</summary>
    Task CancelAsync(string chargeId, CancellationToken cancellationToken);

    /// <summary>Whether a notice carries the secret agreed with the gateway.</summary>
    bool IsAuthentic(string? token);
}
