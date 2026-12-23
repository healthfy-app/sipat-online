using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Options;

namespace SipatOnline.Infrastructure.Pictures;

/// <summary>One picture turned into WebP by one run of ffmpeg, through pipes: nothing is written to the disk.</summary>
public sealed class FfmpegWebp(IOptions<LightPictureOptions> settings)
{
    private readonly LightPictureOptions options = settings.Value;

    public byte[] Convert(byte[] data, string format, int maximumWidth)
    {
        using var process = new Process { StartInfo = Command(format, maximumWidth) };
        process.Start();
        using var limit = new Timer(_ => Stop(process), null, options.ConversionTimeout, Timeout.InfiniteTimeSpan);
        try
        {
            using var output = new MemoryStream();
            // ffmpeg only writes the picture after reading all of it
            process.StandardInput.BaseStream.Write(data);
            process.StandardInput.Close();
            process.StandardOutput.BaseStream.CopyTo(output);
            process.WaitForExit();
            if (process.ExitCode != 0 || output.Length < 16) throw new InvalidOperationException($"ffmpeg ended with {process.ExitCode}");
            return Whole(output.ToArray());
        }
        finally
        {
            Stop(process);
        }
    }

    private ProcessStartInfo Command(string format, int maximumWidth)
    {
        var info = new ProcessStartInfo(options.FfmpegPath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true
        };
        // the format comes from the file's signature and is fixed here, and nothing but the pipe may be read: what
        // someone sends never makes ffmpeg open another file, and a picture of absurd dimensions is refused
        foreach (var argument in new[]
        {
            "-hide_banner", "-loglevel", "fatal", "-protocol_whitelist", "pipe", "-max_pixels", "40000000", "-threads", "1",
            "-f", format, "-i", "pipe:0", "-frames:v", "1",
            "-vf", $"scale='min({maximumWidth.ToString(CultureInfo.InvariantCulture)},iw)':-1:flags=lanczos",
            // image2pipe hands over the file libwebp made; the webp format needs to go back in the file, and a pipe cannot
            "-c:v", "libwebp", "-quality", "82", "-compression_level", "4", "-f", "image2pipe", "pipe:1"
        })
        {
            info.ArgumentList.Add(argument);
        }

        return info;
    }

    /// <summary>Browsers refuse a WebP whose sizes do not add up, even when ffmpeg itself still opens it.</summary>
    private static byte[] Whole(byte[] webp)
    {
        if (!webp.AsSpan(0, 4).SequenceEqual("RIFF"u8) || !webp.AsSpan(8, 4).SequenceEqual("WEBP"u8) ||
            BinaryPrimitives.ReadUInt32LittleEndian(webp.AsSpan(4)) != webp.Length - 8)
            throw new InvalidOperationException("ffmpeg did not write a whole WebP");
        long at = 12;
        while (at + 8 <= webp.Length)
        {
            var size = BinaryPrimitives.ReadUInt32LittleEndian(webp.AsSpan((int)at + 4));
            at += 8 + size + (size & 1);
        }

        return at == webp.Length ? webp : throw new InvalidOperationException("ffmpeg wrote a WebP with a part missing");
    }

    private static void Stop(Process process)
    {
        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or AggregateException)
        {
            // it ended meanwhile
        }
    }
}
