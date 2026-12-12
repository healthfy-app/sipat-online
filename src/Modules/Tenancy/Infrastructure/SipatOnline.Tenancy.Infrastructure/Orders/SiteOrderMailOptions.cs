namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The e-mails of a paid order, under <c>SipatOnline:SiteOrders</c>; the mail server is the one of the quotes.</summary>
public sealed class SiteOrderMailOptions
{
    public const string SectionName = "SipatOnline:SiteOrders";

    /// <summary>The site, as https://sipatonline.com: the link in the e-mail goes to its order page.</summary>
    public string SiteUrl { get; set; } = string.Empty;

    /// <summary>How often the server looks for an order just paid.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>How long after a try that failed the next one comes, and how many there are: about a day of them.</summary>
    public TimeSpan RetryAfter { get; set; } = TimeSpan.FromMinutes(10);

    public int Attempts { get; set; } = 144;
}
