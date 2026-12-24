using System.Buffers.Binary;
using PdfSharp.Drawing;

namespace SipatOnline.Infrastructure.Pictures;

/// <summary>Whether a file is the picture of a logo: a PNG that the PDF library draws, no heavier and no larger than asked.</summary>
public static class PngLogoValidator
{
    private const int HeaderBytes = 24;

    public static bool IsValid(byte[] data, int maximumBytes, int maximumPixels)
    {
        if (data.Length < HeaderBytes || data.Length > maximumBytes ||
            !data.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
            !data.AsSpan(12, 4).SequenceEqual("IHDR"u8)) return false;
        var width = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(16, 4));
        var height = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(20, 4));
        if (width < 1 || width > maximumPixels || height < 1 || height > maximumPixels) return false;
        try
        {
            using var stream = new MemoryStream(data);
            using var image = XImage.FromStream(stream);
            return image.PixelWidth == width && image.PixelHeight == height;
        }
        catch (Exception failure) when (failure is ArgumentException or InvalidOperationException or NotSupportedException or IOException)
        {
            return false;
        }
    }
}
