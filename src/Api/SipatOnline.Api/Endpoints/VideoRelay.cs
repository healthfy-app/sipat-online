using System.Buffers;
using System.Diagnostics.Metrics;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Api.Endpoints;

/// <summary>
/// A video file handed over by the API itself instead of a link to the storage. It is what the player asks for
/// (<c>?via=server</c>) when the viewer's network does not reach the storage, and how a storage without links serves.
/// The API reads from the storage only the stretch the browser asks for and passes it on as it comes: nothing is kept
/// on this machine, and a viewer who stops reading stops the read at the storage too.
/// </summary>
internal static class VideoRelay
{
    /// <summary>The meter of the videos that went through the API (the telemetry panel adds them up).</summary>
    public const string MeterName = "SipatOnline.Video";

    public const string MissingCode = "learning.platform_course.video_file_missing";

    private const int CopyBufferBytes = 128 * 1024;

    private static readonly Meter Meter = new(MeterName);

    private static readonly Counter<long> Requests = Meter.CreateCounter<long>(
        "sipat.video.relay.requests", description: "Requests for a video file answered by the API itself");

    private static readonly Counter<long> Bytes = Meter.CreateCounter<long>(
        "sipat.video.relay.bytes", unit: "By", description: "Bytes of video the API passed on from the storage");

    /// <summary>
    /// Scheme and host of the storage the video links point to, or null when the API serves the files itself. The
    /// session answers with it, so the app checks that the viewer's network reaches the storage as soon as somebody
    /// is signed in, long before a video is opened. It is no secret: every link to a video shows it.
    /// </summary>
    public static string? StorageOrigin(IPlatformCourseVideoStorage storage) =>
        storage.PlaybackOrigin?.GetLeftPart(UriPartial.Authority);

    /// <summary>True only for <c>via=server</c>: any other value keeps the usual answer (the link to the storage).</summary>
    public static bool Asked(string? via) => string.Equals(via, "server", StringComparison.Ordinal);

    /// <param name="storedContentType">The type the video was sent with: the one of its 720p. The 480p and the 1080p are always made as MP4.</param>
    /// <param name="asked">The player asked for it (plan B), as opposed to a storage that has no links to give.</param>
    public static IResult Serve(
        IPlatformCourseVideoStorage storage, Guid videoId, VideoRendition rendition, string storedContentType, bool asked) =>
        new RelayResult(
            storage, videoId, rendition,
            rendition == VideoRendition.Hd720 ? storedContentType : rendition == VideoRendition.DubEs ? "audio/mp4" : "video/mp4", asked);

    /// <summary>
    /// The one stretch a player asks for: "bytes=100-" or "bytes=100-199". No header, several stretches or
    /// "the last N bytes" get the whole file, which every player accepts.
    /// </summary>
    internal static (long? From, long? To) SingleRange(HttpRequest request)
    {
        var header = request.GetTypedHeaders().Range;
        if (header is null
            || !string.Equals(header.Unit.Value, "bytes", StringComparison.OrdinalIgnoreCase)
            || header.Ranges.Count != 1)
        {
            return (null, null);
        }

        var only = header.Ranges.Single();
        return only.From is { } from && (only.To is not { } to || to >= from) ? (from, only.To) : (null, null);
    }

    private sealed class RelayResult(
        IPlatformCourseVideoStorage storage, Guid videoId, VideoRendition rendition, string contentType, bool asked) : IResult
    {
        public async Task ExecuteAsync(HttpContext httpContext)
        {
            var cancellationToken = httpContext.RequestAborted;
            var response = httpContext.Response;
            var (from, to) = SingleRange(httpContext.Request);

            VideoByteRange? range;
            try
            {
                range = await storage.OpenRangeAsync(videoId, rendition, from, to, cancellationToken);
            }
            catch (VideoRangeNotSatisfiableException unsatisfiable)
            {
                response.StatusCode = StatusCodes.Status416RangeNotSatisfiable;
                if (unsatisfiable.TotalLength is { } total)
                {
                    response.Headers.ContentRange = $"bytes */{total}";
                }

                return;
            }

            if (range is null)
            {
                await Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: MissingCode,
                    detail: "O arquivo do vídeo não está disponível no armazenamento.",
                    extensions: new Dictionary<string, object?> { ["code"] = MissingCode }).ExecuteAsync(httpContext);
                return;
            }

            var logger = httpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(VideoRelay));
            // "copy": from the copy this machine keeps of the storage; "storage": fetched from the storage for this request
            var source = range.FromLocalCopy ? "copy" : "storage";
            var tags = new KeyValuePair<string, object?>[] { new("rendition", rendition.ToString()), new("asked", asked), new("source", source) };
            long sent = 0;
            await using (range)
            {
                response.StatusCode = from is null ? StatusCodes.Status200OK : StatusCodes.Status206PartialContent;
                response.ContentType = contentType;
                response.ContentLength = range.Length;
                response.Headers.AcceptRanges = "bytes";
                if (from is not null)
                {
                    response.Headers.ContentRange = $"bytes {range.From}-{range.To}/{range.TotalLength}";
                }

                // a private file, and far too large to be worth a copy on the viewer's disk
                response.Headers.CacheControl = "private, no-store";
                // the proxy passes it on as it comes: it must not read the whole file ahead into its own disk
                response.Headers["X-Accel-Buffering"] = "no";
                // "copy" or "storage": where this machine got the bytes, to check from a browser that the copy is in use
                response.Headers["X-Video-Source"] = source;

                if (asked && (from ?? 0) == 0)
                {
                    // once per playback (its first stretch): how many videos needed the server shows in the logs
                    logger.LogInformation(
                        "Video {VideoId} {Rendition} goes through the server, read from the {Source}: the viewer's network did not reach the storage",
                        videoId, rendition, source);
                }

                var buffer = ArrayPool<byte>.Shared.Rent(CopyBufferBytes);
                try
                {
                    int read;
                    while ((read = await range.Content.ReadAsync(buffer.AsMemory(0, CopyBufferBytes), cancellationToken)) > 0)
                    {
                        await response.Body.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                        sent += read;
                    }
                }
                catch (Exception) when (cancellationToken.IsCancellationRequested)
                {
                    // the viewer left, paused for long or jumped to another point: the browser asks again from where it wants
                }
                catch (Exception exception)
                {
                    // the storage stopped in the middle: the answer is cut, and the browser asks for the rest again
                    logger.LogWarning(exception, "Video {VideoId} {Rendition} stopped after {Sent} bytes", videoId, rendition, sent);
                    httpContext.Abort();
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(buffer);
                    Requests.Add(1, tags);
                    Bytes.Add(sent, tags);
                }
            }
        }
    }
}
