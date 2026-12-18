using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// Tells the operation that an order was joined to the company of its customer but the company the order had opened could not
/// be turned off: it may still answer at its own address, and somebody has to turn it off by hand.
/// </summary>
public interface IJoinAlarm
{
    void CompanyStayedOn(SiteOrder order, Guid companyId, DomainError error);
}
