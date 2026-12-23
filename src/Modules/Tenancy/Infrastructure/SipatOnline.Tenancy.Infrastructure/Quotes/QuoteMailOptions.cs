namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>
/// The mail server of SIPAT Online and who at the operation reads the e-mails of the site, under <c>SipatOnline:QuoteMail</c>
/// (the name the environments already have, from when only the quotes sent e-mail). Without a host, or without anyone to
/// send to, no e-mail leaves: they wait in the queue, and the quotes and the orders are kept all the same.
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

    /// <summary>The hour written in the e-mail is Brasília's (no daylight saving since 2019).</summary>
    public TimeSpan ClockOffset { get; set; } = TimeSpan.FromHours(-3);

    public bool IsOn => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(To) &&
        !string.IsNullOrWhiteSpace(string.IsNullOrWhiteSpace(From) ? User : From);

    /// <summary>The server can be reached as it is written here, on or off.</summary>
    public bool IsValid => Port is > 0 and <= ushort.MaxValue && Timeout > TimeSpan.Zero;
}
