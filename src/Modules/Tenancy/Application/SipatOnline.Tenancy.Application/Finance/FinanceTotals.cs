using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// The year in numbers. <see cref="Overdue"/> is of every year: what was due before today and has not come in.
/// <see cref="People"/> adds each company's biggest sale, and <see cref="PreviousReceived"/> is what came in the year before.
/// </summary>
public sealed record FinanceTotals(
    decimal Received,
    decimal ToReceive,
    decimal Overdue,
    int OverdueSales,
    int Sales,
    int SiteSales,
    int Companies,
    int People,
    decimal PreviousReceived,
    RenewalAmount Renewal);
