namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>
/// The colors of SIPAT Online on what the server draws, the e-mails (MailPalette) and the quote (QuoteInk): the site's own
/// (src/Site/src/site.css). A color only one of the two uses stays with it.
/// </summary>
internal static class BrandPalette
{
    public const string Green = "#14694b";
    public const string Gold = "#ffd166";
    public const string White = "#ffffff";

    /// <summary>The three weights of a text: what is read first, what explains it, and the small print.</summary>
    public const string Ink = "#0e2a22";
    public const string Soft = "#3f524a";
    public const string Muted = "#52635b";
}
