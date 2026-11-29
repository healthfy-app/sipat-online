namespace SipatOnline.Infrastructure.Chat;

/// <summary>
/// A profile picture as it is kept: a JPEG with nothing in it but the image. What a camera writes beside the image
/// (where and when the picture was taken, the phone, a thumbnail, comments) is left out, so a picture never tells
/// more about the person than what it shows.
/// </summary>
public static class JpegPicture
{
    public const int MaximumBytes = 400 * 1024;
    public const int MaximumSide = 1024;

    /// <summary>The picture without its metadata, or null when it is not a JPEG that can be kept.</summary>
    public static byte[]? Clean(byte[] data)
    {
        if (data.Length < 4 || data.Length > MaximumBytes || data[0] != 0xFF || data[1] != 0xD8) return null;
        using var clean = new MemoryStream(data.Length);
        clean.Write(data, 0, 2);
        var position = 2;
        var sized = false;
        while (position + 4 <= data.Length)
        {
            if (data[position] != 0xFF) return null;
            var marker = data[position + 1];
            // fill bytes before a marker
            if (marker == 0xFF)
            {
                position++;
                continue;
            }

            var length = (data[position + 2] << 8) | data[position + 3];
            if (length < 2 || position + 2 + length > data.Length) return null;

            // the image itself starts here: everything from this point on is kept as it is
            if (marker == 0xDA)
            {
                if (!sized) return null;
                clean.Write(data, position, data.Length - position);
                return clean.ToArray();
            }

            // the frame header carries the size: height and width after the precision byte
            if (marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
            {
                if (length < 7) return null;
                var height = (data[position + 5] << 8) | data[position + 6];
                var width = (data[position + 7] << 8) | data[position + 8];
                if (height is < 1 or > MaximumSide || width is < 1 or > MaximumSide) return null;
                sized = true;
            }

            // APP1 (Exif, XMP) to APP15 and comments go; the colour profile (APP2) and Adobe's colour marker (APP14) stay
            var metadata = marker == 0xFE || (marker is >= 0xE1 and <= 0xEF and not (0xE2 or 0xEE));
            if (!metadata) clean.Write(data, position, 2 + length);
            position += 2 + length;
        }

        return null;
    }
}
