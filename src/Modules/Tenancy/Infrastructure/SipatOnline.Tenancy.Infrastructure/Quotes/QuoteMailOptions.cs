namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>
/// The e-mail SIPAT Online gets for each quote made on the site, under <c>SipatOnline:QuoteMail</c>. Without a host, or
/// without anyone to send to, no e-mail leaves; the quotes are kept all the same, and the operation sees them.
/// </summary>
public sealed class QuoteMailOptions
{
    public const string SectionName = "SipatOnline:QuoteMail";

    /// <summary>The SMTP server, as mail.sipatonline.com.br; empty turns the e-mail off.</summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>The submission port, with STARTTLS.</summary>
    public int Port { get; set; } = 587;

    public string User { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    /// <summary>Who the e-mail comes from; empty, the user of the server.</summary>
    public string From { get; set; } = string.Empty;

    /// <summary>Who gets it: one address, or several separated by commas.</summary>
    public string To { get; set; } = string.Empty;

    /// <summary>How long one attempt waits for the server.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How many times an e-mail is tried, and how long between the tries.</summary>
    public int Attempts { get; set; } = 3;

    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>The hour written in the e-mail is Brasília's (no daylight saving since 2019).</summary>
    public TimeSpan ClockOffset { get; set; } = TimeSpan.FromHours(-3);

    public bool IsOn => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(To) &&
        !string.IsNullOrWhiteSpace(string.IsNullOrWhiteSpace(From) ? User : From);
}
