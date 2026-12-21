using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// Makes the dub the queue picked, in its own work folder. What becomes of the outcome is <see cref="DubResults"/>'s.
/// </summary>
public sealed class VideoDubPipeline(
    DubSoundtrack soundtrack,
    DubResults results,
    VideoConversionOptions conversion,
    VideoCaptionActivity activity,
    TimeProvider clock,
    ILoggerFactory loggers)
{
    /// <summary>The category the dub logs had before the pipeline left the processor, so the Aspire filters keep finding them.</summary>
    private const string LogCategory = "SipatOnline.Learning.Infrastructure.Captions.VideoDubProcessor";

    private readonly ILogger logger = loggers.CreateLogger(LogCategory);

    /// <summary>What the queue's activity says while a dub is made, so the panel can tell it from a translation.</summary>
    public static string ActivityOf(string language) => $"dub:{language}";

    public async Task DubAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        var folder = ConversionWorkspace.DubFolder(conversion, videoId);
        activity.Start(videoId, clock.GetUtcNow(), ActivityOf(language));
        try
        {
            var speaker = soundtrack.SpeakerOf(await results.VoiceAsync(videoId, language, cancellationToken));
            var vtt = await results.SubtitlesAsync(videoId, language, cancellationToken)
                ?? throw new InvalidOperationException("O vídeo não tem legenda neste idioma para dublar.");
            var characters = await soundtrack.MakeAsync(videoId, language, vtt, speaker, folder, cancellationToken);
            await results.RecordAsync(videoId, language, DubStatus.Ready, null, characters, speaker, cancellationToken);
            logger.LogInformation("Video {VideoId} got its dub in {Language} ({Characters} characters)", videoId, language, characters);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (WorkersAiLimitException)
        {
            // not now, not the video's fault: it stays in the queue without spending an attempt (see the worker)
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not dub video {VideoId} in {Language}", videoId, language);
            await results.RecordAsync(videoId, language, DubStatus.Failed, exception.Message, null, null, CancellationToken.None);
        }
        finally
        {
            activity.Stop(videoId);
            try
            {
                ConversionWorkspace.DeleteFolder(folder);
            }
            catch (IOException)
            {
            }
        }
    }
}
