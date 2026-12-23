using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Infrastructure.Adapters;
using SipatOnline.Tenancy.Infrastructure.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>The addresses of the e-mails, from the settings of this environment.</summary>
public sealed class SiteMailDesk(IOptions<QuoteMailOptions> server, IOptions<SiteMailOptions> site, SiteAddress address, IPortalAddresses portals) : ISiteMailDesk
{
    public string Operation => server.Value.To;

    public string Answers => server.Value.To.Split(',')[0].Trim();

    public TimeSpan ClockOffset => server.Value.ClockOffset;

    public TimeSpan WelcomeAfter => site.Value.WelcomeAfter;

    public string ChatAddress => site.Value.ChatAddress;

    public string Site => address.Value;

    public string EntriesPage => $"{portals.Operation}/platform/pendentes";

    public string OrderPage(string ticket) => $"{address.Value}/pedido#{ticket}";

    public string BuyPage(string plan, int people) => $"{address.Value}/contratar?plano={Uri.EscapeDataString(plan)}&pessoas={people}";

    // the tickets go after the #, which the browser never sends: they stay out of every server's log
    public string RenewPage(string ticket) => $"{address.Value}/contratar#renovar={Uri.EscapeDataString(ticket)}";

    public string PartnerPage(string ticket) => $"{address.Value}/contratar?plano=Diamante#parceiro={Uri.EscapeDataString(ticket)}";
}
