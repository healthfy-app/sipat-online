namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>The orders whose payment may have entered, or been given back, without a notice.</summary>
public interface IWaitingOrders
{
    /// <summary>
    /// The charges by Pix and by card of the orders that wait for the payment, or were paid and have no portal yet: of those
    /// that could still be paid since then, the newest first.
    /// </summary>
    Task<IReadOnlyList<string>> ChargesAsync(DateTimeOffset since, int take, CancellationToken cancellationToken);

    /// <summary>
    /// The boletos of the orders that wait for the payment, or that the operation said were paid and the gateway did not say
    /// yet: of those that could still be paid since then, the newest first.
    /// </summary>
    Task<IReadOnlyList<string>> BoletosAsync(DateTimeOffset since, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Of these paid charges, the ones that are news: no order says it was paid by them, because it still waits, or because it
    /// was paid by another.
    /// </summary>
    Task<IReadOnlyList<string>> UnsettledAsync(IReadOnlyList<string> charges, CancellationToken cancellationToken);
}
