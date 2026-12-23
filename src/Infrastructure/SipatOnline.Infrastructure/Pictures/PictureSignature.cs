namespace SipatOnline.Infrastructure.Pictures;

/// <summary>What a picture is, told by its first bytes and never by the name or the type it was sent with.</summary>
public static class PictureSignature
{
    private static readonly byte[] Png = [137, 80, 78, 71, 13, 10, 26, 10];

    /// <summary>The ffmpeg format that reads the picture; null when it only looks right as it is, or is not a picture we convert.</summary>
    public static string? FfmpegFormat(byte[] data)
    {
        if (data.Length < 12) return null;
        if (data.AsSpan().StartsWith(Png)) return "png_pipe";
        // a JPEG in print colours (CMYK), or with a colour profile, or turned by its EXIF, only looks right as it is
        if (data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) return IsPlainJpeg(data) ? "jpeg_pipe" : null;
        if (data.AsSpan().StartsWith("RIFF"u8) && data.AsSpan(8, 4).SequenceEqual("WEBP"u8)) return "webp_pipe";
        return null;
    }

    private static bool IsPlainJpeg(byte[] data)
    {
        for (var at = 2; at + 10 < data.Length && data[at] == 0xFF;)
        {
            var marker = data[at + 1];
            if (marker == 0xFF)
            {
                at++;
                continue;
            }

            var body = data.AsSpan(at + 4);
            if (marker is 0xC0 or 0xC1 or 0xC2) return body[5] != 4;
            if (marker == 0xE2 && body.StartsWith("ICC_PROFILE"u8) && body[..Math.Min(body.Length, 4096)].IndexOf("sRGB"u8) < 0) return false;
            if (marker == 0xE1 && body.StartsWith("Exif"u8) && IsTurned(body)) return false;
            at += 2 + (data[at + 2] << 8 | data[at + 3]);
        }

        return false;
    }

    /// <summary>The Exif orientation (tag 0x0112) is there and is not the normal one.</summary>
    private static bool IsTurned(ReadOnlySpan<byte> exif)
    {
        if (exif.Length < 16) return false;
        var little = exif[6] == (byte)'I';
        var head = exif[6..];
        int Two(ReadOnlySpan<byte> at) => little ? at[0] | at[1] << 8 : at[0] << 8 | at[1];
        var start = little ? head[4] | head[5] << 8 : head[6] << 8 | head[7];
        if (start + 2 > head.Length) return true;
        var count = Two(head[start..]);
        for (var item = 0; item < count; item++)
        {
            var at = start + 2 + item * 12;
            if (at + 12 > head.Length) return true;
            if (Two(head[at..]) == 0x0112) return Two(head[(at + 8)..]) != 1;
        }

        return false;
    }
}
