using Microsoft.Extensions.Logging;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// Makes what the queue picked: the Portuguese subtitles of one video from its speech, or their translation to another
/// language. What becomes of the outcome is <see cref="CaptionResults"/>'s.
/// </summary>
public sealed class VideoCaptionPipeline(
    SpeechTranscription transcription,
    CaptionTranslators translators,
    CaptionResults results,
    VideoCaptionActivity activity,
    TimeProvider clock,
    ILogger<VideoCaptionPipeline> logger)
{
    /// <summary>Makes the subtitles of one video in another language, from its Portuguese ones.</summary>
    public async Task TranslateAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        activity.Start(videoId, clock.GetUtcNow(), language);
        try
        {
            var source = await results.PortugueseSourceAsync(videoId, cancellationToken)
                ?? throw new InvalidOperationException("O vídeo não tem legenda em português para traduzir.");
            var sentences = CaptionSentences.Build(CaptionSentences.Parse(source));
            if (sentences.Count == 0)
            {
                throw new InvalidOperationException("A legenda em português está vazia.");
            }

            var engine = translators.For(language);
            var translated = await engine.TranslateAsync(sentences.Select(sentence => sentence.Text).ToList(), language, cancellationToken);
            await results.RecordAsync(
                videoId, CaptionStatus.Ready, CaptionSentences.ToVtt(sentences, translated), null, cancellationToken, language, engine.Engine);
            logger.LogInformation("Video {VideoId} got its subtitles in {Language}", videoId, language);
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
            logger.LogWarning(exception, "Could not translate the subtitles of video {VideoId} to {Language}", videoId, language);
            await results.RecordAsync(videoId, CaptionStatus.Failed, null, exception.Message, CancellationToken.None, language);
        }
        finally
        {
            activity.Stop(videoId);
        }
    }

    /// <summary>Makes the Portuguese subtitles of one video; new ones send their translations back to the queue.</summary>
    public async Task CaptionAsync(Guid videoId, CancellationToken cancellationToken)
    {
        activity.Start(videoId, clock.GetUtcNow());
        try
        {
            var vtt = await transcription.TranscribeAsync(videoId, cancellationToken);
            await results.RecordAsync(videoId, vtt is null ? CaptionStatus.Empty : CaptionStatus.Ready, vtt, null, cancellationToken);
            if (vtt is not null)
            {
                await results.QueueTranslationsAsync(videoId, cancellationToken);
            }

            logger.LogInformation(vtt is null ? "Video {VideoId} has no speech to caption" : "Video {VideoId} got its subtitles", videoId);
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
            logger.LogWarning(exception, "Could not caption video {VideoId}", videoId);
            await results.RecordAsync(videoId, CaptionStatus.Failed, null, exception.Message, CancellationToken.None);
        }
        finally
        {
            activity.Stop(videoId);
        }
    }
}
