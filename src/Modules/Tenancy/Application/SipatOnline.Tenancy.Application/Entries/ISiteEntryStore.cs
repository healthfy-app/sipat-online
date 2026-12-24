using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Domain.Entries;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// The orders whose company asked to come in before the payment, as the operation reads and changes them. Each change is one
/// conditional update that says whether it was this call that made it.
/// </summary>
public interface ISiteEntryStore
{
    /// <summary>
    /// The entries the filter lets through, without those of the demonstration companies, as the screen shows them. The pending
    /// ones come with the ones to decide about first, and among them who is at the door before who is still to create the
    /// password; then the ones that owe, with what was due before <paramref name="today"/> before the rest. The other lists
    /// come with the newest first.
    /// </summary>
    Task<Page<SiteOrder>> PageAsync(EntryFilter filter, PageRequest page, DateOnly today, CancellationToken cancellationToken);

    /// <summary>How many entries stand in each way, among the ones the search finds; late is what was due before <paramref name="today"/>.</summary>
    Task<IReadOnlyList<EntryTally>> TallyAsync(string? search, DateOnly today, CancellationToken cancellationToken);

    /// <summary>How many companies the operation has to decide about: the ones ready at the door, and the ones that paid after it kept them out.</summary>
    Task<int> CountWaitingAsync(CancellationToken cancellationToken);

    /// <summary>The order that opened a company, when it has an entry; never a renewal, which opened none.</summary>
    Task<SiteOrder?> OfCompanyAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>
    /// Moves the entry of an order and gives the order as it is after it; null when the entry was not where it was said to be.
    /// Inside a transaction it also holds the order until the end of it.
    /// </summary>
    Task<SiteOrder?> MoveAsync(Guid id, EntryStatus from, EntryStatus to, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>Keeps when the company of an order was let in for the first time. A moment already kept stays as it is.</summary>
    Task KeepLetInAsync(Guid id, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>
    /// Says by hand where the money of an order is. One said to be paid that nobody had confirmed is marked as paid by hand.
    /// False when the order is no longer as it was seen.
    /// </summary>
    Task<bool> SayPaymentAsync(Guid id, SiteOrderStatus seen, OrderPaymentStatus payment, DateTimeOffset at, CancellationToken cancellationToken);
}
