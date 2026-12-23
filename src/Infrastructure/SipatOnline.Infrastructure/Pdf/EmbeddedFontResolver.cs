using PdfSharp.Fonts;

namespace SipatOnline.Infrastructure.Pdf;

/// <summary>Resolves every PDF font to the embedded Noto Sans, regular or bold: no machine needs a font installed.</summary>
internal sealed class EmbeddedFontResolver : IFontResolver
{
    private const string Regular = "NotoSans", Bold = "NotoSans-Bold";

    public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) => new(bold ? Bold : Regular);

    public byte[] GetFont(string faceName)
    {
        var file = faceName == Bold ? "NotoSans-Bold.ttf" : "NotoSans-Regular.ttf";
        using var stream = typeof(EmbeddedFontResolver).Assembly.GetManifestResourceStream($"SipatOnline.Infrastructure.Pdf.Assets.{file}")
            ?? throw new InvalidOperationException($"The PDF font is missing: {file}");
        using var output = new MemoryStream();
        stream.CopyTo(output);
        return output.ToArray();
    }
}
