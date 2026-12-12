namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The orders still waiting for a payment that may have entered without a notice.</summary>
public interface IWaitingOrders
{
    /// <summary>The charges of the orders made since then and still waiting, the newest first.</summary>
    Task<IReadOnlyList<string>> ChargesAsync(DateTimeOffset since, int take, CancellationToken cancellationToken);
}
