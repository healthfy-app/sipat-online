namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// The colours and the type of the e-mails: the site's own (src/Site/src/site.css), written on each element because a
/// mail program may drop the style sheet.
/// </summary>
internal static class MailPalette
{
    public const string Canvas = "#f3f5f4";
    public const string Surface = "#ffffff";
    public const string Gray = "#e6eae8";
    public const string GrayLine = "#d3dad6";
    public const string Forest = "#0b241f";
    public const string ForestBox = "#12332c";
    public const string ForestLine = "#1f4038";
    public const string OnForest = "#c3d6cb";
    public const string OnForestMuted = "#9fbcae";
    public const string Mint = "#7fe0a6";
    public const string MintSoft = "#e2f1e7";
    public const string Signal = "#ffd166";
    public const string Brand = "#14694b";
    public const string Ink = "#0e2a22";
    public const string InkSoft = "#3f524a";
    public const string Muted = "#52635b";
    public const string Rule = "#dfe5e2";

    /// <summary>The fonts every device already has: a web font would be one more thing a mail program blocks.</summary>
    public const string Type = "font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,'Helvetica Neue',Arial,sans-serif;";
}
