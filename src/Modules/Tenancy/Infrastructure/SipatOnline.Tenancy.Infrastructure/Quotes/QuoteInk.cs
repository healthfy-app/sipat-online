using PdfSharp.Drawing;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>The colors of the quote: the site's light ones (src/Site/src/quote/draw.ts) and the metal of each plan.</summary>
internal static class QuoteInk
{
    public static readonly XColor Ink = Hex(0x0e2a22);
    public static readonly XColor Soft = Hex(0x3f524a);
    public static readonly XColor Muted = Hex(0x52635b);
    public static readonly XColor Brand = Hex(0x14694b);
    public static readonly XColor Leaf = Hex(0x00a650);
    public static readonly XColor Line = Hex(0xd5dbd8);
    public static readonly XColor Faint = Hex(0xe7ecea);
    public static readonly XColor Mint = Hex(0xedf7f0);
    public static readonly XColor White = Hex(0xffffff);

    public static (XColor Fill, XColor Edge) Metal(CompanyPlan plan) => plan switch
    {
        CompanyPlan.Bronze => (Hex(0xe0a672), Hex(0xc38450)),
        CompanyPlan.Prata => (Hex(0xd6dde3), Hex(0xaab6c0)),
        CompanyPlan.Ouro => (Hex(0xffd166), Hex(0xeab02a)),
        CompanyPlan.Diamante => (Hex(0xa6e1fb), Hex(0x4fb9ea)),
        _ => throw new ArgumentOutOfRangeException(nameof(plan), plan, null),
    };

    private static XColor Hex(int value) => XColor.FromArgb((value >> 16) & 0xff, (value >> 8) & 0xff, value & 0xff);
}
