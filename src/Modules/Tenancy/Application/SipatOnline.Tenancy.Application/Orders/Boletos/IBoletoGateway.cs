using SipatOnline.Tenancy.Application.Orders.Charging;

namespace SipatOnline.Tenancy.Application.Orders.Boletos;

/// <summary>
/// What the gateway does for the boletos beyond what it does for any charge (<see cref="IPaymentGateway"/>). Each call that it
/// does not answer throws <see cref="PaymentGatewayException"/>.
/// </summary>
public interface IBoletoGateway
{
    /// <summary>The charges of the site that were paid from that day on, even those that another charge had replaced in their order.</summary>
    Task<IReadOnlyList<string>> PaidSinceAsync(DateOnly day, CancellationToken cancellationToken);

    /// <summary>The boleto as a PDF, or null when there is none yet.</summary>
    Task<byte[]?> FileAsync(string chargeId, CancellationToken cancellationToken);
}
