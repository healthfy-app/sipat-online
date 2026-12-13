namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// An order as the buyer sees it, opened by its ticket. <see cref="Confirming"/> says that a card typed on the site was sent
/// and its answer has not come: the page waits and asks again, and offers no other way to pay in the meantime.
/// </summary>
public sealed record SiteOrderView(string Ticket, SiteOrder Order, bool Confirming = false);
