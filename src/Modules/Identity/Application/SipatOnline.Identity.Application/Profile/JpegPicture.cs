namespace SipatOnline.Identity.Application.Profile;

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
        while (JpegSegment.At(data, position) is { } segment)
        {
            if (segment.IsFrame)
            {
                if (!segment.FitsIn(data, MaximumSide)) return null;
                sized = true;
            }

            if (segment.IsImage && !sized) return null;
            if (!segment.IsMetadata) clean.Write(data, segment.Start, segment.End - segment.Start);
            position = segment.End;
            // the file ends where the image ends, so nothing (a program, another file) travels hidden after it
            if (segment.IsImage && data[position + 1] == JpegSegment.EndOfPicture)
            {
                clean.Write(data, position, 2);
                return clean.ToArray();
            }
        }

        return null;
    }
}
