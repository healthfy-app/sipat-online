using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>
/// What the buyer's page is told of an order, field by field, so that nothing else of it ever comes along by accident: the
/// CNPJ and the phone stay here.
/// </summary>
internal sealed record SiteOrderAnswer(
    string Ticket,
    string Number,
    string Status,
    string Plan,
    int People,
    decimal Value,
    string Company,
    string Key,
    string Email,
    string Method,
    string? PageUrl,
    string? BoletoUrl,
    string? PixCode,
    SiteBoletoAnswer? Boleto,
    string Entry,
    bool Opened,
    // another SIPAT of a company that exists: there is no password to create, the buyer comes in with theirs
    bool Renewal,
    DateOnly? RenewedUntil)
{
    public static SiteOrderAnswer Of(SiteOrderView view, DateTimeOffset now)
    {
        var order = view.Order;
        return new SiteOrderAnswer(
            view.Ticket,
            order.Number,
            order.Status.ToString(),
            order.Plan.ToString(),
            order.People,
            order.Value,
            order.Buyer.Company,
            order.Buyer.Key,
            order.Buyer.Email,
            order.Method.ToString(),
            order.Charge?.PageAt(now),
            order.Charge?.BoletoUrl,
            order.Charge?.PixCode,
            SiteBoletoAnswer.Of(order, now),
            order.Entry.ToString(),
            Opened: order.CompanyId is not null,
            Renewal: order.IsRenewal,
            order.RenewedAccessUntil);
    }
}
