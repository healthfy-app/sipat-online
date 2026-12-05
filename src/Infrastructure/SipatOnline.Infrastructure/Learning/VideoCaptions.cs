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

namespace SipatOnline.Infrastructure.Learning;

/// <summary>
/// The subtitles of a video in one language, as WebVTT. One row per video and language: the Portuguese one is made from
/// the speech, other languages can be added later (a translation of the same cues, with the same times).
/// </summary>
public sealed class PlatformVideoCaptionEntity
{
    public const string Portuguese = "pt-BR";
    public const string Ready = "Ready";
    /// <summary>Transcribed, but nobody speaks in the video (music only): nothing to show.</summary>
    public const string Empty = "Empty";
    public const string Failed = "Failed";
    /// <summary>Asked for by hand from the library: goes ahead of the rest of the queue.</summary>
    public const string Queued = "Queued";
    /// <summary>Made, but turned off by the operation: kept (and downloadable), not shown in the player.</summary>
    public const string Disabled = "Disabled";

    public Guid VideoId { get; set; }

    public string Language { get; set; } = Portuguese;

    public string Status { get; set; } = Ready;

    public string? Vtt { get; set; }

    public string? Error { get; set; }

    public int Attempts { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class PlatformVideoCaptionEntityConfiguration : IEntityTypeConfiguration<PlatformVideoCaptionEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoCaptionEntity> builder)
    {
        builder.ToTable("PlatformVideoCaptions", "learning");
        builder.HasKey(caption => new { caption.VideoId, caption.Language });
        builder.Property(caption => caption.Language).HasMaxLength(16).IsRequired();
        builder.Property(caption => caption.Status).HasMaxLength(16).IsRequired();
        builder.Property(caption => caption.Error).HasMaxLength(500);
        builder.HasOne<PlatformCourseVideoEntity>()
            .WithMany()
            .HasForeignKey(caption => caption.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>The one switch of the subtitles queue: paused, nothing new is captioned (not even what was asked for).</summary>
public sealed class CaptionQueueStateEntity
{
    public const int SingleId = 1;

    public int Id { get; set; } = SingleId;

    public bool Paused { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class CaptionQueueStateEntityConfiguration : IEntityTypeConfiguration<CaptionQueueStateEntity>
{
    public void Configure(EntityTypeBuilder<CaptionQueueStateEntity> builder)
    {
        builder.ToTable("CaptionQueueState", "learning");
        builder.HasKey(state => state.Id);
        builder.Property(state => state.Id).ValueGeneratedNever();
    }
}

/// <summary>The name each subtitle language shows in the player's menu.</summary>
public static class CaptionLabels
{
    public static string Of(string language) => language switch
    {
        "pt-BR" or "pt" => "Português",
        "es" => "Español",
        "en" => "English",
        _ => language
    };
}

/// <summary>
/// Subtitles from the speech with Whisper on Cloudflare Workers AI (billed per audio minute). Off until both
/// <see cref="AccountId"/> and <see cref="ApiToken"/> are set: then a worker gives every ready video its subtitles,
/// new uploads and the videos from before alike, one at a time.
/// </summary>
public sealed class VideoCaptionOptions
{
    public const string SectionName = "SipatOnline:Captions";

    public string AccountId { get; set; } = string.Empty;

    /// <summary>A Cloudflare API token with only "Workers AI Read". Never logged.</summary>
    public string ApiToken { get; set; } = string.Empty;

    public string Model { get; set; } = "@cf/openai/whisper-large-v3-turbo";

    /// <summary>
    /// False (the default): only the videos someone asks for in the library ("Legendar este vídeo") get subtitles.
    /// True: the whole library is captioned too, slowly, one video at a time.
    /// </summary>
    public bool AutoCaption { get; set; }

    /// <summary>The audio goes in pieces of this length, so a long video never makes one oversized request.</summary>
    public TimeSpan PieceLength { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>A failed video is tried again after this long, up to <see cref="MaximumAttempts"/> times.</summary>
    public TimeSpan RetryAfter { get; set; } = TimeSpan.FromMinutes(30);

    public int MaximumAttempts { get; set; } = 3;

    public bool Enabled => !string.IsNullOrWhiteSpace(AccountId) && !string.IsNullOrWhiteSpace(ApiToken);
}

/// <summary>What Whisper said about one piece of audio: its phrases, each with the time of every word.</summary>
public sealed record SpeechSegment(
    [property: JsonPropertyName("start")] double Start,
    [property: JsonPropertyName("end")] double End,
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("no_speech_prob")] double NoSpeechProbability,
    [property: JsonPropertyName("avg_logprob")] double AverageLogProbability,
    [property: JsonPropertyName("compression_ratio")] double CompressionRatio,
    [property: JsonPropertyName("words")] IReadOnlyList<SpeechWord>? Words);

public sealed record SpeechWord(
    [property: JsonPropertyName("word")] string Word,
    [property: JsonPropertyName("start")] double Start,
    [property: JsonPropertyName("end")] double End);

/// <summary>Turns Whisper's phrases into subtitles people can read: two short lines at most, a few seconds each.</summary>
public static partial class CaptionCues
{
    public const int LineLength = 42;
    private const int CueLength = LineLength * 2;
    private const double LongestCue = 6.0;
    private const double PauseBreak = 1.0;

    public sealed record Cue(double Start, double End, string Text);

    /// <summary>
    /// The cues of the whole video. <paramref name="pieces"/> are the transcriptions of the audio pieces in order, each
    /// starting at its index times <paramref name="pieceSeconds"/>. Music and silence Whisper put into words are dropped.
    /// </summary>
    public static IReadOnlyList<Cue> Build(IReadOnlyList<IReadOnlyList<SpeechSegment>> pieces, double pieceSeconds)
    {
        var cues = new List<Cue>();
        for (var index = 0; index < pieces.Count; index++)
        {
            var offset = index * pieceSeconds;
            foreach (var segment in pieces[index].Where(IsSpeech))
            {
                var words = segment.Words is { Count: > 0 }
                    ? segment.Words.Where(word => !string.IsNullOrWhiteSpace(word.Word)).ToList()
                    : [new SpeechWord(segment.Text ?? string.Empty, segment.Start, segment.End)];
                AddCues(cues, words, offset);
            }
        }

        return cues;
    }

    public static string ToVtt(IReadOnlyList<Cue> cues)
    {
        var text = new StringBuilder("WEBVTT\n\n");
        foreach (var cue in cues)
        {
            text.Append(Time(cue.Start)).Append(" --> ").Append(Time(cue.End)).Append('\n')
                .Append(Wrap(cue.Text)).Append("\n\n");
        }

        return text.ToString();
    }

    /// <summary>
    /// False for what is not speech: a phrase Whisper itself thinks is silence, a loop of the same words, or a label of
    /// the background ("Música", "Aplausos") it writes over music.
    /// </summary>
    public static bool IsSpeech(SpeechSegment segment)
    {
        var text = segment.Text?.Trim() ?? string.Empty;
        if (text.Length == 0 || NoiseLabel().IsMatch(text))
        {
            return false;
        }

        if (segment.NoSpeechProbability > 0.6 && segment.AverageLogProbability < -1.0)
        {
            return false;
        }

        return segment.CompressionRatio <= 2.4;
    }

    private static void AddCues(List<Cue> cues, List<SpeechWord> words, double offset)
    {
        var current = new List<SpeechWord>();
        foreach (var word in words)
        {
            if (current.Count > 0)
            {
                var text = Join(current);
                var gap = word.Start - current[^1].End;
                var tooLong = text.Length + word.Word.Trim().Length + 1 > CueLength || word.End - current[0].Start > LongestCue;
                var sentenceEnded = text.Length >= 20 && ".?!".Contains(text[^1], StringComparison.Ordinal);
                if (tooLong || gap > PauseBreak || sentenceEnded)
                {
                    Flush(cues, current, offset);
                }
            }

            current.Add(word);
        }

        Flush(cues, current, offset);
    }

    private static void Flush(List<Cue> cues, List<SpeechWord> words, double offset)
    {
        if (words.Count == 0)
        {
            return;
        }

        var start = offset + words[0].Start;
        // a cue stays at least a second, without running into the next phrase
        var end = Math.Max(offset + words[^1].End, start + 1.0);
        if (cues.Count > 0 && cues[^1].End > start)
        {
            cues[^1] = cues[^1] with { End = start };
        }

        cues.Add(new Cue(start, end, Join(words)));
        words.Clear();
    }

    private static string Join(IEnumerable<SpeechWord> words) =>
        string.Join(' ', words.Select(word => word.Word.Trim())).Trim();

    /// <summary>One line, or two of about the same length broken at a space.</summary>
    private static string Wrap(string text)
    {
        if (text.Length <= LineLength)
        {
            return text;
        }

        var middle = text.Length / 2;
        var before = text.LastIndexOf(' ', middle);
        var after = text.IndexOf(' ', middle);
        var cut = before < 0 ? after : after < 0 ? before : middle - before <= after - middle ? before : after;
        return cut <= 0 ? text : $"{text[..cut]}\n{text[(cut + 1)..]}";
    }

    private static string Time(double seconds)
    {
        var time = TimeSpan.FromMilliseconds(Math.Round(Math.Max(0, seconds) * 1000));
        return string.Create(CultureInfo.InvariantCulture, $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}.{time.Milliseconds:000}");
    }

    [GeneratedRegex(@"^[\s\[\(\*♪.,!-]*(m[úu]sica|aplausos|risos|sil[êe]ncio|legendas?.*|transcri[çc][ãa]o.*)[\s\]\)\*♪.,!-]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NoiseLabel();
}

/// <summary>Sends a piece of audio to Whisper on Workers AI and reads back its phrases.</summary>
public sealed class WorkersAiSpeechClient(HttpClient http, VideoCaptionOptions options)
{
    public async Task<IReadOnlyList<SpeechSegment>> TranscribeAsync(string audioPath, CancellationToken cancellationToken)
    {
        var audio = Convert.ToBase64String(await File.ReadAllBytesAsync(audioPath, cancellationToken));
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://api.cloudflare.com/client/v4/accounts/{Uri.EscapeDataString(options.AccountId)}/ai/run/{options.Model}")
        {
            Content = JsonContent.Create(new { audio, language = "pt", vad_filter = true })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiToken);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Workers AI respondeu {(int)response.StatusCode}: {body[..Math.Min(body.Length, 300)]}", null, response.StatusCode);
        }

        var envelope = await response.Content.ReadFromJsonAsync<WhisperEnvelope>(cancellationToken);
        return envelope?.Result?.Segments ?? [];
    }

    private sealed record WhisperEnvelope([property: JsonPropertyName("result")] WhisperResult? Result);

    private sealed record WhisperResult([property: JsonPropertyName("segments")] IReadOnlyList<SpeechSegment>? Segments);
}

/// <summary>Makes the Portuguese subtitles of one video: its audio from the stored 720p, Whisper, then the cues.</summary>
public sealed class VideoCaptionProcessor(
    PlatformDbContext db,
    IPlatformCourseVideoStorage storage,
    FfmpegVideoTranscoder transcoder,
    WorkersAiSpeechClient speech,
    VideoCaptionOptions options,
    VideoConversionOptions conversion,
    VideoCaptionActivity activity,
    TimeProvider clock,
    ILogger<VideoCaptionProcessor> logger)
{
    private const string SipatProvider = nameof(VideoProvider.Sipat);
    private const string ReadyVideo = nameof(PlatformVideoStatus.Ready);

    /// <summary>
    /// The next video to caption: one asked for by hand first, then one without Portuguese subtitles (newest first),
    /// or one whose try failed a while ago.
    /// </summary>
    public async Task<Guid?> NextVideoAsync(CancellationToken cancellationToken)
    {
        if (await IsPausedAsync(cancellationToken))
        {
            return null;
        }

        var retryBefore = clock.GetUtcNow() - options.RetryAfter;
        var language = PlatformVideoCaptionEntity.Portuguese;
        var queued = PlatformVideoCaptionEntity.Queued;
        var asked = await db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.Language == language && caption.Status == queued)
            .OrderBy(caption => caption.UpdatedAt)
            .Select(caption => (Guid?)caption.VideoId)
            .FirstOrDefaultAsync(cancellationToken);
        if (asked is not null || !options.AutoCaption)
        {
            return asked;
        }

        var failed = PlatformVideoCaptionEntity.Failed;
        var maximum = options.MaximumAttempts;
        return await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Provider == SipatProvider && video.Status == ReadyVideo)
            .Where(video => !db.PlatformVideoCaptions.Any(caption => caption.VideoId == video.Id && caption.Language == language &&
                !(caption.Status == failed && caption.Attempts < maximum && caption.UpdatedAt < retryBefore)))
            .OrderByDescending(video => video.CreatedAt)
            .Select(video => (Guid?)video.Id)
            .FirstOrDefaultAsync(cancellationToken);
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
    public async Task<bool> SetDisabledAsync(Guid videoId, bool disabled, CancellationToken cancellationToken)
    {
        var language = PlatformVideoCaptionEntity.Portuguese;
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
        var status = activity.Current?.VideoId == videoId ? "Running" : row?.Status ?? "None";
        return new VideoCaptionState(status, row?.HasVtt ?? false, row?.Error, row?.UpdatedAt, options.Enabled);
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

        return new VideoCaptionProgress(
            options.Enabled, options.AutoCaption, await IsPausedAsync(cancellationToken), total, captioned, empty, failed,
            Math.Max(0, total - captioned - empty - failed), asked, now?.VideoId, title, now?.StartedAt);
    }

    public async Task CaptionAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(WorkFolder(), videoId.ToString("N"));
        activity.Start(videoId, clock.GetUtcNow());
        try
        {
            var vtt = await TranscribeAsync(videoId, folder, cancellationToken);
            await SaveAsync(videoId, vtt is null ? PlatformVideoCaptionEntity.Empty : PlatformVideoCaptionEntity.Ready, vtt, null, cancellationToken);
            logger.LogInformation(vtt is null ? "Video {VideoId} has no speech to caption" : "Video {VideoId} got its subtitles", videoId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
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

    private async Task SaveAsync(Guid videoId, string status, string? vtt, string? error, CancellationToken cancellationToken)
    {
        var language = PlatformVideoCaptionEntity.Portuguese;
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
        if (status != PlatformVideoCaptionEntity.Failed) row.Vtt = vtt; // a failed retry keeps the subtitles it had
        row.Error = error is null ? null : error[..Math.Min(error.Length, 500)];
        row.Attempts = status == PlatformVideoCaptionEntity.Failed ? row.Attempts + 1 : row.Attempts;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }

    private string WorkFolder() =>
        Path.Combine(string.IsNullOrWhiteSpace(conversion.WorkPath) ? Path.GetTempPath() : conversion.WorkPath, "captions");
}

/// <summary>The video this instance is captioning right now, for the progress the library shows.</summary>
public sealed class VideoCaptionActivity
{
    private readonly Lock gate = new();
    private (Guid VideoId, DateTimeOffset StartedAt)? current;

    public (Guid VideoId, DateTimeOffset StartedAt)? Current
    {
        get { lock (gate) return current; }
    }

    public void Start(Guid videoId, DateTimeOffset at)
    {
        lock (gate) current = (videoId, at);
    }

    public void Stop(Guid videoId)
    {
        lock (gate)
        {
            if (current?.VideoId == videoId) current = null;
        }
    }
}

/// <summary>
/// One video: <paramref name="Status"/> is None, Queued, Running, Ready, Disabled (made, turned off), Empty (no speech) or Failed;
/// <paramref name="HasCaptions"/> says whether there are subtitles to show (old ones stay while new ones are made).
/// </summary>
public sealed record VideoCaptionState(string Status, bool HasCaptions, string? Error, DateTimeOffset? UpdatedAt, bool Configured);

/// <summary>How far the library is: every video of ours, and how many already have subtitles.</summary>
/// <paramref name="Waiting"/> counts every video still without subtitles; <paramref name="Asked"/> only those asked for
/// by hand (with <paramref name="AutoCaption"/> off, the only ones the queue will caption).
/// <summary>One video in the breakdown of the subtitles queue; <paramref name="Status"/> as in <see cref="VideoCaptionState"/>.</summary>
public sealed record VideoCaptionItem(
    Guid VideoId,
    string Title,
    long DurationMilliseconds,
    string Status,
    string? Error,
    int Attempts,
    DateTimeOffset? UpdatedAt);

public sealed record VideoCaptionProgress(
    bool Configured,
    bool AutoCaption,
    bool Paused,
    int Total,
    int Captioned,
    int WithoutSpeech,
    int Failed,
    int Waiting,
    int Asked,
    Guid? CurrentVideoId,
    string? CurrentTitle,
    DateTimeOffset? CurrentSince);

/// <summary>Gives every ready video its subtitles, one at a time, while the transcription is configured.</summary>
public sealed class VideoCaptionWorker(IServiceScopeFactory scopes, ILogger<VideoCaptionWorker> logger) : BackgroundService
{
    public static readonly TimeSpan IdleInterval = TimeSpan.FromMinutes(1);
    /// <summary>A pause between two videos: the queue goes slowly on purpose, so the machine never feels it.</summary>
    public static readonly TimeSpan BetweenVideos = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = IdleInterval;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<VideoCaptionProcessor>();
                if (await processor.NextVideoAsync(stoppingToken) is { } videoId)
                {
                    await processor.CaptionAsync(videoId, stoppingToken);
                    wait = BetweenVideos;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The subtitles worker could not read the videos");
            }

            try
            {
                await Task.Delay(wait, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
