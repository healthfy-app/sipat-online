using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application.Pictures;

namespace SipatOnline.Infrastructure.Pictures;

/// <summary>Converts pictures with the ffmpeg of the image, each one once, and keeps the results in memory.</summary>
public sealed class LightPictureConverter(IOptions<LightPictureOptions> settings, FfmpegWebp webp, ILogger<LightPictureConverter> log)
    : ILightPictures, IDisposable
{
    private readonly LightPictureOptions options = settings.Value;
    private readonly MemoryCache kept = new(new MemoryCacheOptions { SizeLimit = settings.Value.KeptBytes });
    private readonly ConcurrentDictionary<string, Lazy<Task<byte[]?>>> running = new();
    private readonly SemaphoreSlim slots = new(settings.Value.AtOnce);

    public async Task<LightVersion> GetAsync(string hash, byte[] data, int maximumWidth, CancellationToken cancellationToken)
    {
        if (data.Length <= options.SmallEnoughBytes || PictureSignature.FfmpegFormat(data) is not { } format) return new(true, null);
        var key = $"{hash}/{maximumWidth}";
        if (kept.TryGetValue(key, out byte[]? known)) return Answer(known);

        // everyone asking for the same picture waits for the same conversion, which does not end with whoever asked first
        var conversion = running.GetOrAdd(key, _ => new(() => ConvertAndKeepAsync(key, data, format, maximumWidth))).Value;
        try
        {
            return Answer(await conversion.WaitAsync(options.Patience, cancellationToken));
        }
        catch (TimeoutException)
        {
            return new(false, null);
        }
    }

    /// <summary>What was kept of a conversion: null is that it failed, empty is that the original is already the lighter one.</summary>
    private static LightVersion Answer(byte[]? result) => new(result is not null, result is { Length: > 0 } ? result : null);

    private async Task<byte[]?> ConvertAndKeepAsync(string key, byte[] data, string format, int maximumWidth)
    {
        byte[]? light = null;
        await slots.WaitAsync();
        try
        {
            // on a thread of its own: in a rush of requests the pool is busy, and a conversion waiting for it would time out
            light = await Task.Factory.StartNew(() => webp.Convert(data, format, maximumWidth), CancellationToken.None,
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
            // a failure is tried again in a while, not at every request
            if (light is null) entry.AbsoluteExpirationRelativeToNow = options.RetryAfter;
            kept.Set(key, light, entry);
            running.TryRemove(key, out _);
        }

        return light;
    }

    public void Dispose()
    {
        kept.Dispose();
        slots.Dispose();
    }
}
