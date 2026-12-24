using System.Globalization;
using PdfSharp.Drawing;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>The colors of the quote: the brand's, the light ones of the site's own quote (src/Site/src/quote/draw.ts) and the metal of each plan.</summary>
internal static class QuoteInk
{
    public static readonly XColor Ink = Hex(BrandPalette.Ink);
    public static readonly XColor Soft = Hex(BrandPalette.Soft);
    public static readonly XColor Muted = Hex(BrandPalette.Muted);
    public static readonly XColor Brand = Hex(BrandPalette.Green);
    public static readonly XColor Leaf = Hex("#00a650");
    public static readonly XColor Line = Hex("#d5dbd8");
    public static readonly XColor Faint = Hex("#e7ecea");
    public static readonly XColor Mint = Hex("#edf7f0");
    public static readonly XColor White = Hex(BrandPalette.White);

    public static (XColor Fill, XColor Edge) Metal(CompanyPlan plan) => plan switch
    {
        CompanyPlan.Bronze => (Hex("#e0a672"), Hex("#c38450")),
        CompanyPlan.Prata => (Hex("#d6dde3"), Hex("#aab6c0")),
        CompanyPlan.Ouro => (Hex(BrandPalette.Gold), Hex("#eab02a")),
        CompanyPlan.Diamante => (Hex("#a6e1fb"), Hex("#4fb9ea")),
        _ => throw new ArgumentOutOfRangeException(nameof(plan), plan, null),
    };

    private static XColor Hex(string color)
    {
        var value = int.Parse(color.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        return XColor.FromArgb((value >> 16) & 0xff, (value >> 8) & 0xff, value & 0xff);
    }
}
