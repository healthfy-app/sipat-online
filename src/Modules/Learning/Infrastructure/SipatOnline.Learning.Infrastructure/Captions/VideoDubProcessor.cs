using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Makes the dub of one video: every sentence of its translated subtitles spoken and laid over the original.</summary>
public sealed class VideoDubProcessor(
    PlatformDbContext db,
    IPlatformCourseVideoStorage storage,
    FfmpegVideoTranscoder transcoder,
    ISpeechSynthesizer voice,
    VideoCaptionOptions options,
    VideoConversionOptions conversion,
    VideoCaptionActivity activity,
    TimeProvider clock,
    ILogger<VideoDubProcessor> logger)
{
    /// <summary>What the queue's activity says while a dub is made, so the panel can tell it from a translation.</summary>
    public static string ActivityOf(string language) => $"dub:{language}";

    /// <summary>The next dub asked for, or one whose try failed a while ago.</summary>
    public async Task<CaptionJob?> NextAsync(CancellationToken cancellationToken)
    {
        var retryBefore = clock.GetUtcNow() - options.RetryAfter;
        var maximum = options.MaximumAttempts;
        var queued = PlatformVideoDubEntity.Queued;
        var failed = PlatformVideoDubEntity.Failed;
        var next = await db.PlatformVideoDubs.AsNoTracking()
            .Where(dub => dub.Status == queued || (dub.Status == failed && dub.Attempts < maximum && dub.UpdatedAt < retryBefore))
            .OrderBy(dub => dub.UpdatedAt)
            .Select(dub => new { dub.VideoId, dub.Language })
            .FirstOrDefaultAsync(cancellationToken);
        return next is null ? null : new CaptionJob(next.VideoId, next.Language);
    }

    /// <summary>The dub the operation put at the front of the queue, the first one put there first; null when there is none.</summary>
    public async Task<FrontJob?> FrontAsync(CancellationToken cancellationToken)
    {
        var queued = PlatformVideoDubEntity.Queued;
        var next = await db.PlatformVideoDubs.AsNoTracking()
            .Where(dub => dub.Status == queued && dub.PrioritizedAt != null && dub.PrioritizedAt >= dub.UpdatedAt)
            .OrderBy(dub => dub.PrioritizedAt)
            .Select(dub => new { dub.VideoId, dub.Language, dub.PrioritizedAt })
            .FirstOrDefaultAsync(cancellationToken);
        return next is null ? null : new FrontJob(new CaptionJob(next.VideoId, next.Language), next.PrioritizedAt!.Value);
    }

    /// <summary>"Passar na frente": the dub of one video, already waiting in the queue, goes before everything else. False when it is not waiting.</summary>
    public async Task<bool> PutInFrontAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        var row = await db.PlatformVideoDubs.SingleOrDefaultAsync(
            dub => dub.VideoId == videoId && dub.Language == language && dub.Status == PlatformVideoDubEntity.Queued, cancellationToken);
        if (row is null)
        {
            return false;
        }

        row.PrioritizedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// Puts the dub of one video in the queue (again, when it has one: the old sound stays until the new one).
    /// False when the video has no subtitles in that language to speak, or the language has no voice.
    /// </summary>
    public async Task<bool> RequestAsync(Guid videoId, string language, string? asked, CancellationToken cancellationToken)
    {
        if (PlatformVideoDubEntity.RenditionOf(language) is null || !await db.PlatformVideoCaptions.AnyAsync(
                caption => caption.VideoId == videoId && caption.Language == language && caption.Vtt != null, cancellationToken))
        {
            return false;
        }

        var row = await db.PlatformVideoDubs.SingleOrDefaultAsync(dub => dub.VideoId == videoId && dub.Language == language, cancellationToken);
        if (row is null)
        {
            row = new PlatformVideoDubEntity { VideoId = videoId, Language = language };
            db.PlatformVideoDubs.Add(row);
        }

        row.Status = PlatformVideoDubEntity.Queued;
        row.Voice = PlatformVideoDubEntity.VoiceOf(asked);
        row.Error = null;
        row.Attempts = 0;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>True once the video has a dub to play in that language (an old one counts while a new one is made).</summary>
    public Task<bool> HasAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        db.PlatformVideoDubs.AsNoTracking().AnyAsync(dub => dub.VideoId == videoId && dub.Language == language && dub.Speaker != null, cancellationToken);

    public async Task DubAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(
            string.IsNullOrWhiteSpace(conversion.WorkPath) ? Path.GetTempPath() : conversion.WorkPath, "dubs", videoId.ToString("N"));
        activity.Start(videoId, clock.GetUtcNow(), ActivityOf(language));
        try
        {
            var asked = await db.PlatformVideoDubs.AsNoTracking()
                .Where(dub => dub.VideoId == videoId && dub.Language == language)
                .Select(dub => dub.Voice)
                .SingleOrDefaultAsync(cancellationToken);
            var speaker = voice.SpeakerOf(PlatformVideoDubEntity.VoiceOf(asked));
            var characters = await MakeAsync(videoId, language, speaker, folder, cancellationToken);
            await SaveAsync(videoId, language, PlatformVideoDubEntity.Ready, null, characters, speaker, cancellationToken);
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
            await SaveAsync(videoId, language, PlatformVideoDubEntity.Failed, exception.Message, null, null, CancellationToken.None);
        }
        finally
        {
            activity.Stop(videoId);
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    /// <summary>Speaks, fits and mixes; the characters spoken.</summary>
    private async Task<int> MakeAsync(Guid videoId, string language, string speaker, string folder, CancellationToken cancellationToken)
    {
        var rendition = PlatformVideoDubEntity.RenditionOf(language) ?? throw new InvalidOperationException("Não há voz para este idioma.");
        var vtt = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId && caption.Language == language && caption.Vtt != null)
            .Select(caption => caption.Vtt)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("O vídeo não tem legenda neste idioma para dublar.");
        var sentences = CaptionSentences.Build(CaptionSentences.Parse(vtt));
        if (sentences.Count == 0) throw new InvalidOperationException("A legenda deste idioma está vazia.");

        Directory.CreateDirectory(folder);
        var paths = new List<string>(sentences.Count);
        var durations = new List<double>(sentences.Count);
        for (var index = 0; index < sentences.Count; index++)
        {
            var path = Path.Combine(folder, string.Create(CultureInfo.InvariantCulture, $"s-{index:000}.mp3"));
            await voice.SynthesizeAsync(sentences[index].Text, language, speaker, path, cancellationToken);
            var milliseconds = await transcoder.ProbeDurationMillisecondsAsync(path, cancellationToken)
                ?? throw new InvalidOperationException("Não foi possível ler o áudio de uma das falas.");
            paths.Add(path);
            durations.Add(milliseconds / 1000.0);
        }

        var plan = DubTiming.Plan(sentences, durations, options.DubMaximumSpeed);
        var clips = paths.Select((path, index) => new DubClip(path, plan[index].Start, plan[index].Tempo)).ToList();

        // ffmpeg reads only the sound of the original straight from a signed link; a local storage hands over the file
        var link = await storage.GetPlaybackUrlAsync(videoId, VideoRendition.Hd720, TimeSpan.FromHours(1), cancellationToken);
        string original;
        if (link is not null)
        {
            original = link.AbsoluteUri;
        }
        else
        {
            await using var source = await storage.OpenReadAsync(videoId, VideoRendition.Hd720, cancellationToken)
                ?? throw new InvalidOperationException("O arquivo do vídeo não foi encontrado.");
            original = Path.Combine(folder, "video.mp4");
            await using var copy = File.Create(original);
            await source.CopyToAsync(copy, cancellationToken);
        }

        var output = Path.Combine(folder, "dub.m4a");
        var error = await transcoder.MixDubAsync(original, clips, output, options.DubOriginalVolume, cancellationToken);
        if (error is not null) throw new InvalidOperationException($"Não foi possível montar a faixa de áudio: {error}");
        await storage.SaveRenditionAsync(videoId, rendition, output, cancellationToken);
        return sentences.Sum(sentence => sentence.Text.Length);
    }

    private async Task SaveAsync(Guid videoId, string language, string status, string? error, int? characters, string? speaker, CancellationToken cancellationToken)
    {
        var row = await db.PlatformVideoDubs.SingleOrDefaultAsync(dub => dub.VideoId == videoId && dub.Language == language, cancellationToken);
        if (row is null)
        {
            return; // the video was deleted meanwhile
        }

        row.Status = status;
        row.Error = error is null ? null : error[..Math.Min(error.Length, 500)];
        row.Attempts = status == PlatformVideoDubEntity.Failed ? row.Attempts + 1 : row.Attempts;
        if (characters is { } spoken)
        {
            row.Characters = spoken;
            row.Speaker = speaker;
        }

        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }
}
