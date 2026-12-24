namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// The public site, as its e-mails speak of it: where it is, who is behind it and at what pace the queue leaves. The mail
/// server is the one of <see cref="MailServerOptions"/>.
/// </summary>
public sealed class SiteMailOptions
{
    public const string SectionName = "SipatOnline:Site";

    /// <summary>What the environments still call it, from when only the orders sent e-mail: read first, so that the right name wins.</summary>
    public const string FormerSectionName = "SipatOnline:SiteOrders";

    /// <summary>The site, as https://sipatonline.com. Empty, it is the base domain itself, where the site answers outside production.</summary>
    public string SiteUrl { get; set; } = string.Empty;

    /// <summary>How often the server looks for e-mails that are due, and how many it takes each time.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(15);

    public int Batch { get; set; } = 20;

    /// <summary>How long an e-mail is held by the server that took it; one that dies gives it back after this.</summary>
    public TimeSpan Hold { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>The wait after the first failure; it doubles after each one, up to the longest. Thirty tries are about a day.</summary>
    public TimeSpan FirstRetry { get; set; } = TimeSpan.FromMinutes(1);

    public TimeSpan LongestRetry { get; set; } = TimeSpan.FromHours(1);

    public int Attempts { get; set; } = 30;

    /// <summary>An e-mail older than this is no longer news and does not leave, as after days with the mail server off.</summary>
    public TimeSpan Shelf { get; set; } = TimeSpan.FromDays(3);

    /// <summary>
    /// The welcome waits this long after the portal is created: the certificate of a new address comes by a timer that
    /// runs every ten minutes (deploy/systemd/sipat-certificates.timer), and the link of the e-mail must open.
    /// </summary>
    public TimeSpan WelcomeAfter { get; set; } = TimeSpan.FromMinutes(12);

    /// <summary>How long the ticket of a company's "Fazer outra SIPAT" opens the checkout: enough to choose and pay, short enough that a forwarded link dies.</summary>
    public TimeSpan RenewalTicketLifetime { get; set; } = TimeSpan.FromHours(2);

    /// <summary>What the foot of every e-mail says: the WhatsApp of SIPAT Online and who is behind it.</summary>
    public string Whatsapp { get; set; } = "https://api.whatsapp.com/send?phone=5511932264036";

    /// <summary>Where a conversation with any number opens, as https://wa.me/5511932264036.</summary>
    public string ChatAddress { get; set; } = "https://wa.me";

    public string WhatsappNumber { get; set; } = "(11) 93226-4036";

    public string LegalLine { get; set; } = "MS Serviços de Qualidade de Vida LTDA · CNPJ 15.556.212/0001-27";

    /// <summary>Where the company is, at the foot of the quote: the same the site writes (VITE_COMPANY_ADDRESS).</summary>
    public string CompanyAddress { get; set; } = "Rua Caviana, 210, C1 FDS, Taquara, Jacarepaguá, Rio de Janeiro - RJ, CEP 22730-140";

    /// <summary>The queue is looked at, a few at a time, and an e-mail that fails is tried again, further apart each time.</summary>
    public bool HasPace => Interval > TimeSpan.Zero && Batch > 0 && Hold > TimeSpan.Zero && FirstRetry > TimeSpan.Zero &&
        LongestRetry >= FirstRetry && Attempts > 0 && Shelf > TimeSpan.Zero;

    public bool HasTimes => WelcomeAfter >= TimeSpan.Zero && RenewalTicketLifetime > TimeSpan.Zero;

    /// <summary>Every address an e-mail takes someone to opens; the site's may be left out.</summary>
    public bool HasAddresses => (string.IsNullOrWhiteSpace(SiteUrl) || IsAddress(SiteUrl)) && IsAddress(Whatsapp) && IsAddress(ChatAddress);

    private static bool IsAddress(string text) => Uri.TryCreate(text.Trim(), UriKind.Absolute, out var found) &&
        (found.Scheme == Uri.UriSchemeHttps || found.Scheme == Uri.UriSchemeHttp);
}
