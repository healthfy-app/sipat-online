using PdfSharp.Drawing;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>How a text of the quote is set: the size in points, the color and whether it is bold.</summary>
internal readonly record struct QuoteType(double Size, XColor Color, bool Bold = false);
