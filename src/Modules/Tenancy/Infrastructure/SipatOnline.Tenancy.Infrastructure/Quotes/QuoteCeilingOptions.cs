namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>
/// The ceilings of the e-mails the quotes cause: a buyer asks for one or two, and the whole site for a few dozen on its
/// best hour. The route's own limit already holds each address the requests come from.
/// </summary>
public sealed class QuoteCeilingOptions
{
    public const string SectionName = "SipatOnline:QuoteMails";

    /// <summary>How many quotes the site sends by e-mail to visitors in each stretch.</summary>
    public int Ceiling { get; set; } = 60;

    /// <summary>How many of them go to the same mailbox.</summary>
    public int CeilingEach { get; set; } = 3;

    /// <summary>How many notices of a new quote SIPAT Online gets in each stretch, the downloaded ones too.</summary>
    public int NoticeCeiling { get; set; } = 120;

    /// <summary>How long each stretch lasts.</summary>
    public TimeSpan CeilingEvery { get; set; } = TimeSpan.FromHours(1);

    public bool IsValid => CeilingEach > 0 && Ceiling >= CeilingEach && NoticeCeiling > 0 && CeilingEvery > TimeSpan.Zero;
}
