namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The orders whose payment may have entered, or been given back, without a notice: waiting for it, or paid and not yet a portal.</summary>
public interface IWaitingOrders
{
    /// <summary>Their charges, of those that could still be paid since then, the newest first.</summary>
    Task<IReadOnlyList<string>> ChargesAsync(DateTimeOffset since, int take, CancellationToken cancellationToken);
}
