using PdfSharp.Fonts;

namespace SipatOnline.Infrastructure.Pdf;

/// <summary>
/// The fonts of every PDF the platform draws. PdfSharp keeps one resolver for the whole process, so whoever draws asks here
/// first, and the first to ask puts it in place.
/// </summary>
public static class PdfFonts
{
    private static readonly Lock Gate = new();

    public static void Ensure()
    {
        lock (Gate)
        {
            GlobalFontSettings.FontResolver ??= new EmbeddedFontResolver();
        }
    }
}
