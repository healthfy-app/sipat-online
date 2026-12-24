namespace SipatOnline.Identity.Application.Profile;

/// <summary>One piece of a JPEG file: what it is (its marker) and where it starts and ends.</summary>
internal readonly record struct JpegSegment(byte Marker, int Start, int End)
{
    /// <summary>The marker that closes the picture. It has no content, so it is not a segment.</summary>
    public const byte EndOfPicture = 0xD9;

    private const byte Image = 0xDA;

    public bool IsImage => Marker == Image;

    /// <summary>The header with the size of the picture.</summary>
    public bool IsFrame => Marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC);

    /// <summary>
    /// What is not the picture: APP1 (Exif, XMP) to APP15 and comments. The colour profile (APP2) and Adobe's colour marker
    /// (APP14) are of the picture.
    /// </summary>
    public bool IsMetadata => Marker == 0xFE || Marker is >= 0xE1 and <= 0xEF and not (0xE2 or 0xEE);

    /// <summary>The segment at this place of the file, or null when there is none whole. The image goes on to the next marker.</summary>
    public static JpegSegment? At(byte[] data, int position)
    {
        // fill bytes before a marker
        while (position + 4 <= data.Length && data[position] == 0xFF && data[position + 1] == 0xFF) position++;
        if (position + 4 > data.Length || data[position] != 0xFF) return null;

        var marker = data[position + 1];
        var length = NumberAt(data, position + 2);
        var end = position + 2 + length;
        if (length < 2 || end > data.Length) return null;
        if (marker != Image) return new JpegSegment(marker, position, end);
        // an image without a marker after it was cut short
        end = NextMarker(data, end);
        return end + 1 < data.Length ? new JpegSegment(marker, position, end) : null;
    }

    /// <summary>Whether the size a frame header says is one that is kept.</summary>
    public bool FitsIn(byte[] data, int maximumSide)
    {
        // the height and the width come after the precision byte
        if (End - Start < 9) return false;
        var height = NumberAt(data, Start + 5);
        var width = NumberAt(data, Start + 7);
        return height >= 1 && height <= maximumSide && width >= 1 && width <= maximumSide;
    }

    /// <summary>Where the image's data ends: the next marker that is not part of it (a stuffed byte, a restart); the end of the file, when there is none.</summary>
    private static int NextMarker(byte[] data, int position)
    {
        while (position + 1 < data.Length && (data[position] != 0xFF || data[position + 1] is 0x00 or 0xFF or (>= 0xD0 and <= 0xD7))) position++;
        return position;
    }

    private static int NumberAt(byte[] data, int position) => (data[position] << 8) | data[position + 1];
}
