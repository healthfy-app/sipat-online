using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Where the orders are kept. Each step forward is one conditional update that says whether it was this call that took it:
/// the gateway tells the same payment more than once, and two clicks may arrive together.
/// </summary>
public interface ISiteOrderStore
{
    /// <summary>Keeps a new order; false when there already is one with its id.</summary>
    Task<bool> AddAsync(SiteOrder order, CancellationToken cancellationToken);

    Task<SiteOrder?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Gives the order a new charge in the place of the one it had (<paramref name="seen"/>, or null). False when the order no
    /// longer waits or its charge is another by now, unless it is this very one, which two clicks share. With its first boleto
    /// the order starts to wait for the operation to let its company in.
    /// </summary>
    Task<bool> SetChargeAsync(Guid id, string? seen, PaymentMethod method, PaymentCharge charge, CancellationToken cancellationToken);

    /// <summary>
    /// From waiting to paid, or to active when its company already exists, and from then on its charge is the one that paid it
    /// (<paramref name="by"/>): that one, given back, undoes the purchase. An order the operation marked as paid by hand takes
    /// the same step, now by the gateway's word. False when the order has nothing to wait for or its charge is not
    /// <paramref name="seen"/> any more.
    /// </summary>
    Task<bool> MarkPaidAsync(Guid id, string? seen, GatewayPayment by, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>
    /// Takes the order to open its company: from paid to active; one that waits for a boleto is taken as it is, and goes on
    /// waiting. False when it has a company already, or neither was paid nor asked to come in before. Inside a transaction it
    /// also holds the order until the end of it.
    /// </summary>
    Task<bool> MarkActiveAsync(Guid id, CancellationToken cancellationToken);

    Task SetCompanyAsync(Guid id, Guid companyId, string key, DateTimeOffset at, CancellationToken cancellationToken);

    Task MarkRefundedAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The orders the filter lets through, the newest first, without those of the demonstration companies.</summary>
    Task<Page<SiteOrder>> PageAsync(SiteOrderFilter filter, PageRequest page, CancellationToken cancellationToken);
}
