using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>An order as the buyer sees it, opened by its ticket.</summary>
public sealed record SiteOrderView(string Ticket, SiteOrder Order);
