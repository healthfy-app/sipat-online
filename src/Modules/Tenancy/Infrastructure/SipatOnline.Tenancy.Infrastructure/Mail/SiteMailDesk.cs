using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Infrastructure.Adapters;
using SipatOnline.Tenancy.Infrastructure.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>The addresses of the e-mails, from the settings of this environment.</summary>
public sealed class SiteMailDesk(IOptions<QuoteMailOptions> server, IOptions<SiteMailOptions> site, IOptions<TenantRuntimeOptions> tenant) : ISiteMailDesk
{
    public string Operation => server.Value.To;

    public string Answers => server.Value.To.Split(',')[0].Trim();

    public TimeSpan ClockOffset => server.Value.ClockOffset;

    public TimeSpan WelcomeAfter => site.Value.WelcomeAfter;

    public string OrderPage(string ticket) => $"{Site.TrimEnd('/')}/pedido#{ticket}";

    public string BuyPage(string plan, int people) => $"{Site.TrimEnd('/')}/contratar?plano={Uri.EscapeDataString(plan)}&pessoas={people}";

    /// <summary>Without an address of its own, the site answers at the base domain itself (deploy/scripts/deploy-vm.sh).</summary>
    private string Site => string.IsNullOrWhiteSpace(site.Value.SiteUrl)
        ? PortalAddresses.Address(tenant.Value.BaseDomain.Trim().TrimEnd('.').ToLowerInvariant())
        : site.Value.SiteUrl;
}
