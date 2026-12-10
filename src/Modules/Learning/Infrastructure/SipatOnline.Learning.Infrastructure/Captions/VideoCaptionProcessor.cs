using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Makes the Portuguese subtitles of one video: its audio from the stored 720p, Whisper, then the cues.</summary>
public sealed class VideoCaptionProcessor(
    PlatformDbContext db,
    IPlatformCourseVideoStorage storage,
    FfmpegVideoTranscoder transcoder,
    WorkersAiSpeechClient speech,
    ITextTranslator translator,
    VLibrasGlossTranslator signs,
    VideoCaptionOptions options,
    VideoConversionOptions conversion,
    VideoCaptionActivity activity,
    TimeProvider clock,
    ILogger<VideoCaptionProcessor> logger)
{
    private const string SipatProvider = nameof(VideoProvider.Sipat);
    private const string ReadyVideo = nameof(PlatformVideoStatus.Ready);

    /// <summary>
    /// The next thing to do: a translation waiting (or one whose try failed a while ago) first, then a video asked for
    /// by hand, then a video without Portuguese subtitles (newest first), or one whose try failed a while ago. A
    /// translation takes seconds and a transcription minutes: behind a long queue of Portuguese the Spanish never came.
    /// </summary>
    public async Task<CaptionJob?> NextAsync(CancellationToken cancellationToken)
    {
        if (await IsPausedAsync(cancellationToken))
        {
            return null;
        }

        var retryBefore = clock.GetUtcNow() - options.RetryAfter;
        var language = PlatformVideoCaptionEntity.Portuguese;
        var queued = PlatformVideoCaptionEntity.Queued;
        var failed = PlatformVideoCaptionEntity.Failed;
        var ready = PlatformVideoCaptionEntity.Ready;
        var maximum = options.MaximumAttempts;
        // a translation waits for the Portuguese of its video: it is made from it
        var translation = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language != language
                && (caption.Status == queued || (caption.Status == failed && caption.Attempts < maximum && caption.UpdatedAt < retryBefore)))
            .Where(caption => db.PlatformVideoCaptions.Any(source =>
                source.VideoId == caption.VideoId && source.Language == language && source.Status == ready && source.Vtt != null))
            .OrderBy(caption => caption.UpdatedAt)
            .Select(caption => new { caption.VideoId, caption.Language })
            .FirstOrDefaultAsync(cancellationToken);
        if (translation is not null)
        {
            return new CaptionJob(translation.VideoId, translation.Language);
        }

        var asked = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language == language && caption.Status == queued)
            .OrderBy(caption => caption.UpdatedAt)
            .Select(caption => (Guid?)caption.VideoId)
            .FirstOrDefaultAsync(cancellationToken);
        if (asked is { } first)
        {
            return new CaptionJob(first, language);
        }

        if (!options.AutoCaption)
        {
            return null;
        }

        var next = await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Provider == SipatProvider && video.Status == ReadyVideo)
            .Where(video => !db.PlatformVideoCaptions.Any(caption => caption.VideoId == video.Id && caption.Language == language &&
                !(caption.Status == failed && caption.Attempts < maximum && caption.UpdatedAt < retryBefore)))
            .OrderByDescending(video => video.CreatedAt)
            .Select(video => (Guid?)video.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return next is { } videoId ? new CaptionJob(videoId, language) : null;
    }

    /// <summary>
    /// The item the operation put at the front of the queue, the first one put there first: Portuguese subtitles, or a
    /// translation whose Portuguese is ready. Null when there is none.
    /// </summary>
    public async Task<FrontJob?> FrontAsync(CancellationToken cancellationToken)
    {
        var language = PlatformVideoCaptionEntity.Portuguese;
        var queued = PlatformVideoCaptionEntity.Queued;
        var ready = PlatformVideoCaptionEntity.Ready;
        var next = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Status == queued && caption.PrioritizedAt != null && caption.PrioritizedAt >= caption.UpdatedAt)
            .Where(caption => caption.Language == language || db.PlatformVideoCaptions.Any(source =>
                source.VideoId == caption.VideoId && source.Language == language && source.Status == ready && source.Vtt != null))
            .OrderBy(caption => caption.PrioritizedAt)
            .Select(caption => new { caption.VideoId, caption.Language, caption.PrioritizedAt })
            .FirstOrDefaultAsync(cancellationToken);
        return next is null ? null : new FrontJob(new CaptionJob(next.VideoId, next.Language), next.PrioritizedAt!.Value);
    }

    /// <summary>
    /// "Passar na frente": the subtitles or the translation of one video, already waiting in the queue, go before
    /// everything else (dubs included). False when that item is not waiting.
    /// </summary>
    public async Task<bool> PutInFrontAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        var row = await db.PlatformVideoCaptions.SingleOrDefaultAsync(
            caption => caption.VideoId == videoId && caption.Language == language && caption.Status == PlatformVideoCaptionEntity.Queued,
            cancellationToken);
        if (row is null)
        {
            return false;
        }

        // UpdatedAt stays: it is still when it was asked
        row.PrioritizedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<bool> IsPausedAsync(CancellationToken cancellationToken) =>
        db.CaptionQueueStates.AsNoTracking().AnyAsync(state => state.Id == CaptionQueueStateEntity.SingleId && state.Paused, cancellationToken);

    /// <summary>Pauses or resumes the queue; the video being captioned at that moment still finishes.</summary>
    public async Task SetPausedAsync(bool paused, CancellationToken cancellationToken)
    {
        var state = await db.CaptionQueueStates.SingleOrDefaultAsync(item => item.Id == CaptionQueueStateEntity.SingleId, cancellationToken);
        if (state is null)
        {
            state = new CaptionQueueStateEntity();
            db.CaptionQueueStates.Add(state);
        }

        state.Paused = paused;
        state.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Puts one video at the front of the queue (again, if it already has subtitles: they stay until the new ones).</summary>
    public async Task<bool> RequestAsync(Guid videoId, CancellationToken cancellationToken)
    {
        if (!await db.PlatformCourseVideos.AnyAsync(
                video => video.Id == videoId && video.Provider == SipatProvider && video.Status == ReadyVideo, cancellationToken))
        {
            return false;
        }

        var language = PlatformVideoCaptionEntity.Portuguese;
        var row = await db.PlatformVideoCaptions.SingleOrDefaultAsync(
            caption => caption.VideoId == videoId && caption.Language == language, cancellationToken);
        if (row is null)
        {
            row = new PlatformVideoCaptionEntity { VideoId = videoId, Language = language };
            db.PlatformVideoCaptions.Add(row);
        }

        row.Status = PlatformVideoCaptionEntity.Queued;
        row.Error = null;
        row.Attempts = 0;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// The WebVTT of a video in one language, or null while it has none. Subtitles turned off count as none, unless
    /// <paramref name="includeDisabled"/> (the operation downloading the file).
    /// </summary>
    public Task<string?> VttAsync(Guid videoId, string language, CancellationToken cancellationToken, bool includeDisabled = false)
    {
        var disabled = PlatformVideoCaptionEntity.Disabled;
        return db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId && caption.Language == language && caption.Vtt != null
                && (includeDisabled || caption.Status != disabled))
            .Select(caption => caption.Vtt)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Turns the subtitles of a video off (the player stops showing them; the file stays) or back on.
    /// False when the video has no subtitles made.
    /// </summary>
    public async Task<bool> SetDisabledAsync(
        Guid videoId, bool disabled, CancellationToken cancellationToken, string language = PlatformVideoCaptionEntity.Portuguese)
    {
        var row = await db.PlatformVideoCaptions.SingleOrDefaultAsync(
            caption => caption.VideoId == videoId && caption.Language == language && caption.Vtt != null, cancellationToken);
        if (row is null)
        {
            return false;
        }

        row.Status = disabled ? PlatformVideoCaptionEntity.Disabled : PlatformVideoCaptionEntity.Ready;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Where one video stands: its subtitles (if any), waiting, being made now, or why they failed.</summary>
    public async Task<VideoCaptionState> StateAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var language = PlatformVideoCaptionEntity.Portuguese;
        var row = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId && caption.Language == language)
            .Select(caption => new { caption.Status, HasVtt = caption.Vtt != null, caption.Error, caption.UpdatedAt })
            .SingleOrDefaultAsync(cancellationToken);
        var now = activity.Current;
        var status = now?.VideoId == videoId && now?.Language == language ? "Running" : row?.Status ?? "None";
        var others = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId && caption.Language != language)
            .OrderBy(caption => caption.Language)
            .Select(caption => new { caption.Language, caption.Status, HasVtt = caption.Vtt != null, caption.Error, caption.Revised, caption.Engine })
            .ToListAsync(cancellationToken);
        var translations = others
            .Select(item => new VideoCaptionTranslation(
                item.Language, CaptionLabels.Of(item.Language),
                now?.VideoId == videoId && now?.Language == item.Language ? "Running" : item.Status,
                item.HasVtt, item.Error, item.Revised, item.Engine))
            .ToList();
        var spoken = await db.PlatformVideoDubs.AsNoTracking()
            .Where(dub => dub.VideoId == videoId)
            .OrderBy(dub => dub.Language)
            .Select(dub => new { dub.Language, dub.Status, dub.Error, dub.Speaker, dub.Voice })
            .ToListAsync(cancellationToken);
        var dubs = spoken
            .Select(item => new VideoDubState(
                item.Language, CaptionLabels.Of(item.Language),
                now?.VideoId == videoId && now?.Language == VideoDubProcessor.ActivityOf(item.Language) ? "Running" : item.Status,
                item.Speaker != null, item.Error, item.Speaker, PlatformVideoDubEntity.VoiceOf(item.Voice)))
            .ToList();
        return new VideoCaptionState(status, row?.HasVtt ?? false, row?.Error, row?.UpdatedAt, options.Enabled, translations, dubs);
    }

    /// <summary>
    /// Puts the translation of one video in the queue (again, when it has one: the old one stays until the new one, and
    /// a corrected one is given up). False when the video has no Portuguese subtitles to translate from.
    /// </summary>
    public async Task<bool> RequestTranslationAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        var portuguese = PlatformVideoCaptionEntity.Portuguese;
        var ready = PlatformVideoCaptionEntity.Ready;
        if (!PlatformVideoCaptionEntity.IsTranslation(language) || !await db.PlatformVideoCaptions.AnyAsync(
                caption => caption.VideoId == videoId && caption.Language == portuguese && caption.Status == ready && caption.Vtt != null,
                cancellationToken))
        {
            return false;
        }

        await QueueTranslationAsync(videoId, language, keepRevised: false, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Every video with Portuguese subtitles and no translation yet (or a failed one) goes to the queue. How many went.</summary>
    public async Task<int> RequestMissingTranslationsAsync(string language, CancellationToken cancellationToken)
    {
        if (!PlatformVideoCaptionEntity.IsTranslation(language)) return 0;
        var portuguese = PlatformVideoCaptionEntity.Portuguese;
        var ready = PlatformVideoCaptionEntity.Ready;
        var failed = PlatformVideoCaptionEntity.Failed;
        var videos = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language == portuguese && caption.Status == ready && caption.Vtt != null)
            .Where(caption => !db.PlatformVideoCaptions.Any(other =>
                other.VideoId == caption.VideoId && other.Language == language && other.Status != failed))
            .Select(caption => caption.VideoId)
            .ToListAsync(cancellationToken);
        foreach (var videoId in videos)
        {
            await QueueTranslationAsync(videoId, language, keepRevised: true, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return videos.Count;
    }

    /// <summary>
    /// Subtitles written or corrected by a person, in any language: shown as they are and never replaced by the
    /// machine unless someone asks. False when the file has no cue to show or the video is not ours.
    /// </summary>
    public async Task<bool> UploadAsync(Guid videoId, string language, string vtt, CancellationToken cancellationToken)
    {
        var cues = CaptionSentences.Parse(vtt);
        if (cues.Count == 0 || !await db.PlatformCourseVideos.AnyAsync(
                video => video.Id == videoId && video.Provider == SipatProvider, cancellationToken))
        {
            return false;
        }

        var row = await db.PlatformVideoCaptions.SingleOrDefaultAsync(
            caption => caption.VideoId == videoId && caption.Language == language, cancellationToken);
        if (row is null)
        {
            row = new PlatformVideoCaptionEntity { VideoId = videoId, Language = language };
            db.PlatformVideoCaptions.Add(row);
        }

        // written again by us: the file is the player's, whatever the sender's editor did to its lines
        row.Vtt = CaptionCues.ToVtt(cues);
        row.Status = row.Status == PlatformVideoCaptionEntity.Disabled ? PlatformVideoCaptionEntity.Disabled : PlatformVideoCaptionEntity.Ready;
        row.Error = null;
        row.Attempts = 0;
        row.Engine = PlatformVideoCaptionEntity.Manual;
        row.Revised = true;
        row.UpdatedAt = clock.GetUtcNow();
        if (language == PlatformVideoCaptionEntity.Portuguese && row.Status == PlatformVideoCaptionEntity.Ready)
        {
            // the corrected Portuguese is what the other languages are made from
            foreach (var other in options.Languages)
            {
                await QueueTranslationAsync(videoId, other, keepRevised: true, cancellationToken);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task QueueTranslationAsync(Guid videoId, string language, bool keepRevised, CancellationToken cancellationToken)
    {
        var row = await db.PlatformVideoCaptions.SingleOrDefaultAsync(
            caption => caption.VideoId == videoId && caption.Language == language, cancellationToken);
        if (row is null)
        {
            row = new PlatformVideoCaptionEntity { VideoId = videoId, Language = language };
            db.PlatformVideoCaptions.Add(row);
        }
        else if ((keepRevised && row.Revised) || row.Status == PlatformVideoCaptionEntity.Disabled)
        {
            return;
        }

        row.Status = PlatformVideoCaptionEntity.Queued;
        row.Error = null;
        row.Attempts = 0;
        row.Revised = false;
        row.UpdatedAt = clock.GetUtcNow();
    }

    /// <summary>Every video of the library the queue covers, with where its subtitles stand and why they failed.</summary>
    public async Task<IReadOnlyList<VideoCaptionItem>> ListAsync(CancellationToken cancellationToken)
    {
        var language = PlatformVideoCaptionEntity.Portuguese;
        var rows = await (from video in db.PlatformCourseVideos.AsNoTracking()
                          where video.Provider == SipatProvider && video.Status == ReadyVideo
                          join caption in db.PlatformVideoCaptions.AsNoTracking().Where(caption => caption.Language == language)
                              on video.Id equals caption.VideoId into captions
                          from caption in captions.DefaultIfEmpty()
                          select new
                          {
                              video.Id,
                              video.Title,
                              video.DurationMilliseconds,
                              Status = caption == null ? null : caption.Status,
                              Error = caption == null ? null : caption.Error,
                              Attempts = caption == null ? 0 : caption.Attempts,
                              UpdatedAt = caption == null ? (DateTimeOffset?)null : caption.UpdatedAt
                          })
            .ToListAsync(cancellationToken);
        var running = activity.Current?.VideoId;
        return rows
            .Select(row => new VideoCaptionItem(
                row.Id, row.Title, row.DurationMilliseconds, row.Id == running ? "Running" : row.Status ?? "None",
                row.Error, row.Attempts, row.UpdatedAt))
            .OrderBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public async Task<VideoCaptionProgress> ProgressAsync(CancellationToken cancellationToken)
    {
        var language = PlatformVideoCaptionEntity.Portuguese;
        var videos = db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Provider == SipatProvider && video.Status == ReadyVideo);
        var total = await videos.CountAsync(cancellationToken);
        var statuses = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language == language && videos.Any(video => video.Id == caption.VideoId))
            .GroupBy(caption => caption.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        int Count(string status) => statuses.FirstOrDefault(item => item.Status == status)?.Count ?? 0;
        // subtitles turned off were made all the same: they are not waiting for the queue
        var captioned = Count(PlatformVideoCaptionEntity.Ready) + Count(PlatformVideoCaptionEntity.Disabled);
        var empty = Count(PlatformVideoCaptionEntity.Empty);
        var failed = Count(PlatformVideoCaptionEntity.Failed);

        var now = activity.Current;
        string? title = null;
        if (now is { } running)
        {
            title = await db.PlatformCourseVideos.AsNoTracking()
                .Where(video => video.Id == running.VideoId).Select(video => video.Title).SingleOrDefaultAsync(cancellationToken);
        }

        var queued = PlatformVideoCaptionEntity.Queued;
        var asked = await db.PlatformVideoCaptions.AsNoTracking()
            .CountAsync(caption => caption.Language == language && caption.Status == queued, cancellationToken);

        var others = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language != language && videos.Any(video => video.Id == caption.VideoId))
            .GroupBy(caption => new { caption.Language, caption.Status })
            .Select(group => new { group.Key.Language, group.Key.Status, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var translations = others.Select(item => item.Language).Union(options.Languages).Order(StringComparer.Ordinal)
            .Select(code =>
            {
                int Of(string status) => others.FirstOrDefault(item => item.Language == code && item.Status == status)?.Count ?? 0;
                return new CaptionTranslationProgress(
                    code, CaptionLabels.Of(code), Of(PlatformVideoCaptionEntity.Ready) + Of(PlatformVideoCaptionEntity.Disabled),
                    Of(PlatformVideoCaptionEntity.Queued), Of(PlatformVideoCaptionEntity.Failed));
            })
            .ToList();

        // Workers AI said "not now": the queue waits for it, and the panel says so and until when
        var held = activity.Held is { } hold && hold.ResumeAt > clock.GetUtcNow() ? hold : ((DateTimeOffset ResumeAt, bool Daily)?)null;
        return new VideoCaptionProgress(
            options.Enabled, options.AutoCaption, await IsPausedAsync(cancellationToken), total, captioned, empty, failed,
            Math.Max(0, total - captioned - empty - failed), asked, now?.VideoId, title, now?.StartedAt,
            now is { } job && job.Language != language ? job.Language : null, translations,
            held?.ResumeAt, held?.Daily ?? false);
    }

    /// <summary>Makes the subtitles of one video in another language, from its Portuguese ones.</summary>
    public async Task TranslateAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        activity.Start(videoId, clock.GetUtcNow(), language);
        try
        {
            var source = await VttAsync(videoId, PlatformVideoCaptionEntity.Portuguese, cancellationToken)
                ?? throw new InvalidOperationException("O vídeo não tem legenda em português para traduzir.");
            var sentences = CaptionSentences.Build(CaptionSentences.Parse(source));
            if (sentences.Count == 0)
            {
                throw new InvalidOperationException("A legenda em português está vazia.");
            }

            ITextTranslator engine = language == PlatformVideoCaptionEntity.SignLanguage ? signs : translator;
            var translated = await engine.TranslateAsync(sentences.Select(sentence => sentence.Text).ToList(), language, cancellationToken);
            await SaveAsync(
                videoId, PlatformVideoCaptionEntity.Ready, CaptionSentences.ToVtt(sentences, translated), null, cancellationToken, language, engine.Engine);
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
            await SaveAsync(videoId, PlatformVideoCaptionEntity.Failed, null, exception.Message, CancellationToken.None, language);
        }
        finally
        {
            activity.Stop(videoId);
        }
    }

    public async Task CaptionAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(WorkFolder(), videoId.ToString("N"));
        activity.Start(videoId, clock.GetUtcNow());
        try
        {
            var vtt = await TranscribeAsync(videoId, folder, cancellationToken);
            await SaveAsync(videoId, vtt is null ? PlatformVideoCaptionEntity.Empty : PlatformVideoCaptionEntity.Ready, vtt, null, cancellationToken);
            if (vtt is not null)
            {
                // new Portuguese subtitles: their translations are made again, by themselves (a corrected one stays)
                foreach (var other in options.Languages)
                {
                    await QueueTranslationAsync(videoId, other, keepRevised: true, cancellationToken);
                }

                await db.SaveChangesAsync(cancellationToken);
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
            await SaveAsync(videoId, PlatformVideoCaptionEntity.Failed, null, exception.Message, CancellationToken.None);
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

    /// <summary>The WebVTT of the video's speech, or null when nobody speaks in it.</summary>
    private async Task<string?> TranscribeAsync(Guid videoId, string folder, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(folder);
        // ffmpeg reads only the sound straight from a signed link; a local storage hands over the file instead
        var link = await storage.GetPlaybackUrlAsync(videoId, VideoRendition.Hd720, TimeSpan.FromHours(1), cancellationToken);
        string input;
        if (link is not null)
        {
            input = link.AbsoluteUri;
        }
        else
        {
            await using var source = await storage.OpenReadAsync(videoId, VideoRendition.Hd720, cancellationToken)
                ?? throw new InvalidOperationException("O arquivo do vídeo não foi encontrado.");
            input = Path.Combine(folder, "video.mp4");
            await using var copy = File.Create(input);
            await source.CopyToAsync(copy, cancellationToken);
        }

        var pieces = await transcoder.ExtractSpeechAudioAsync(input, Path.Combine(folder, "audio"), options.PieceLength, cancellationToken);
        if (pieces.Count == 0)
        {
            throw new InvalidOperationException("Não foi possível ler o áudio do vídeo.");
        }

        var transcribed = new List<IReadOnlyList<SpeechSegment>>(pieces.Count);
        foreach (var piece in pieces)
        {
            transcribed.Add(await speech.TranscribeAsync(piece, cancellationToken));
        }

        var cues = CaptionCues.Build(transcribed, options.PieceLength.TotalSeconds);
        return cues.Count == 0 ? null : CaptionCues.ToVtt(cues);
    }

    private async Task SaveAsync(
        Guid videoId, string status, string? vtt, string? error, CancellationToken cancellationToken,
        string language = PlatformVideoCaptionEntity.Portuguese, string? engine = null)
    {
        var row = await db.PlatformVideoCaptions.SingleOrDefaultAsync(
            caption => caption.VideoId == videoId && caption.Language == language, cancellationToken);
        if (row is null)
        {
            if (!await db.PlatformCourseVideos.AnyAsync(video => video.Id == videoId, cancellationToken))
            {
                return; // deleted meanwhile
            }

            row = new PlatformVideoCaptionEntity { VideoId = videoId, Language = language };
            db.PlatformVideoCaptions.Add(row);
        }

        row.Status = status;
        if (status != PlatformVideoCaptionEntity.Failed)
        {
            row.Vtt = vtt; // a failed retry keeps the subtitles it had
            row.Engine = engine;
            row.Revised = false;
        }

        row.Error = error is null ? null : error[..Math.Min(error.Length, 500)];
        row.Attempts = status == PlatformVideoCaptionEntity.Failed ? row.Attempts + 1 : row.Attempts;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }

    private string WorkFolder() =>
        Path.Combine(string.IsNullOrWhiteSpace(conversion.WorkPath) ? Path.GetTempPath() : conversion.WorkPath, "captions");
}
