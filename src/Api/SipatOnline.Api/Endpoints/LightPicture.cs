using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Net.Http.Headers;
using SipatOnline.Infrastructure.Learning;

namespace SipatOnline.Api.Endpoints;

/// <summary>
/// A picture answered in WebP, and no wider than it is shown, to a browser that asks for WebP. What is stored never
/// changes: whoever does not ask for WebP (a download, a PDF) and any picture that does not convert get the original.
/// </summary>
internal sealed class LightPicture(byte[] data, string contentType, int maximumWidth) : IResult
{
    public const int CoverWidth = 1600;

    /// <summary>A logo is shown small; this still prints well on the sign-up poster.</summary>
    public const int LogoWidth = 640;

    public async Task ExecuteAsync(HttpContext context)
    {
        context.Response.Headers.Append(HeaderNames.Vary, HeaderNames.Accept);
        var hash = Convert.ToHexStringLower(SHA256.HashData(data));
        byte[]? light = null;
        if (context.Request.Headers.Accept.ToString().Contains("image/webp", StringComparison.OrdinalIgnoreCase))
        {
            var pictures = context.RequestServices.GetRequiredService<LightPictureConverter>();
            (var settled, light) = await pictures.GetAsync(hash, data, maximumWidth, context.RequestAborted);
            // the original stood in for a conversion that was not ready: the browser must not keep it for good
            if (!settled) context.Response.Headers.CacheControl = "private, max-age=60";
        }

        var tag = new EntityTagHeaderValue(light is null ? $"\"{hash[..32]}\"" : $"\"{hash[..32]}-webp{maximumWidth}\"");
        await Results.File(light ?? data, light is null ? contentType : "image/webp", entityTag: tag).ExecuteAsync(context);
    }
}

/// <summary>Converts pictures with the ffmpeg of the image, each one once, and keeps the results in memory.</summary>
internal sealed class LightPictureConverter(IServiceProvider services, ILogger<LightPictureConverter> log) : IDisposable
{
    private const long KeptBytes = 64 * 1024 * 1024;
    private const int SmallEnough = 20 * 1024;
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ConversionTimeout = TimeSpan.FromSeconds(20);
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    private readonly string ffmpeg = services.GetService<VideoConversionOptions>()?.FfmpegPath ?? "ffmpeg";
    private readonly MemoryCache kept = new(new MemoryCacheOptions { SizeLimit = KeptBytes });
    private readonly ConcurrentDictionary<string, Lazy<Task<byte[]?>>> running = new();
    private readonly SemaphoreSlim slots = new(2);

    /// <summary>Settled is false when the original stands in for a conversion still going on, or that failed; Light is null when the original is what to send.</summary>
    public async Task<(bool Settled, byte[]? Light)> GetAsync(string hash, byte[] data, int maximumWidth, CancellationToken token)
    {
        if (data.Length <= SmallEnough || InputFormat(data) is not { } format) return (true, null);
        var key = $"{hash}/{maximumWidth}";
        if (kept.TryGetValue(key, out byte[]? known)) return (known is not null, known is { Length: > 0 } ? known : null);

        // everyone asking for the same picture waits for the same conversion, which does not end with whoever asked first
        var conversion = running.GetOrAdd(key, _ => new(() => ConvertAndKeepAsync(key, data, format, maximumWidth))).Value;
        try
        {
            var result = await conversion.WaitAsync(Patience, token);
            return (result is not null, result is { Length: > 0 } ? result : null);
        }
        catch (TimeoutException)
        {
            return (false, null);
        }
    }

    private async Task<byte[]?> ConvertAndKeepAsync(string key, byte[] data, string format, int maximumWidth)
    {
        // null = it failed, empty = the original is already the lighter one
        byte[]? light = null;
        await slots.WaitAsync();
        try
        {
            // on a thread of its own: in a rush of requests the pool is busy, and a conversion waiting for it would time out
            light = await Task.Factory.StartNew(() => Convert(data, format, maximumWidth), CancellationToken.None,
                TaskCreationOptions.LongRunning, TaskScheduler.Default);
            if (light.Length >= data.Length) light = [];
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            log.LogWarning(exception, "A picture of {Bytes} bytes was not converted: the original is sent", data.Length);
        }
        finally
        {
            slots.Release();
            var entry = new MemoryCacheEntryOptions { Size = Math.Max(light?.Length ?? 0, 256) };
            // a failure is tried again in a minute, not at every request
            if (light is null) entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
            kept.Set(key, light, entry);
            running.TryRemove(key, out _);
        }

        return light;
    }

    private byte[] Convert(byte[] data, string format, int maximumWidth)
    {
        var info = new ProcessStartInfo(ffmpeg)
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

        using var process = new Process { StartInfo = info };
        process.Start();
        using var limit = new Timer(_ => Stop(process), null, ConversionTimeout, Timeout.InfiniteTimeSpan);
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
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException)
        {
            // it ended meanwhile
        }
    }

    private static string? InputFormat(byte[] data)
    {
        if (data.AsSpan().StartsWith(PngSignature)) return "png_pipe";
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

    public void Dispose()
    {
        kept.Dispose();
        slots.Dispose();
    }
}
