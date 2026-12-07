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

    /// <summary>What made a translation: the model's name, or <see cref="Manual"/> for a file sent by the operation.</summary>
    public string? Engine { get; set; }

    /// <summary>Corrected by a person: the automatic translation leaves it alone unless someone asks for a new one.</summary>
    public bool Revised { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// When the operation put it at the front of the queue ("Passar na frente"). It counts only while it is not older
    /// than <see cref="UpdatedAt"/>: asked again or tried, the item goes back to its normal turn.
    /// </summary>
    public DateTimeOffset? PrioritizedAt { get; set; }

    public const string Manual = "manual";

    /// <summary>
    /// Libras, kept like one more language of the subtitles: the same sentences in the same times, each written as the
    /// signs the avatar makes (the gloss). The player never shows it as text.
    /// </summary>
    public const string SignLanguage = "libras";

    /// <summary>The languages a video can be translated to.</summary>
    public static bool IsTranslation(string language) => language is "es" or "en" or SignLanguage;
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
        builder.Property(caption => caption.Engine).HasMaxLength(80);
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
        PlatformVideoCaptionEntity.SignLanguage => "Libras",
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

    /// <summary>The open model on Workers AI that translates the subtitles (same account and token).</summary>
    public string TranslationModel { get; set; } = "@cf/meta/llama-3.3-70b-instruct-fp8-fast";

    /// <summary>
    /// The languages every new Portuguese subtitle is translated to by itself, separated by commas ("es", "es,en").
    /// Empty: only what is asked for in the library is translated.
    /// </summary>
    public string TranslateTo { get; set; } = "es";

    /// <summary>The government's translator from Portuguese to the signs of Libras (VLibras).</summary>
    public string LibrasTranslatorUrl { get; set; } = "https://traducao2.vlibras.gov.br/translate";

    /// <summary>
    /// With the government's translator out, the avatar signs the sentence word by word, as its own site does.
    /// False: the video waits for the translator.
    /// </summary>
    public bool LibrasFallback { get; set; } = true;

    /// <summary>The Aura-2 voice of the dub (Spanish: aquila, celeste, carina, diana, selena, estrella, sirio, nestor, alvaro, javier).</summary>
    public string DubSpeaker { get; set; } = "celeste";

    /// <summary>The Aura-2 voice of the dub when a man's voice is asked for.</summary>
    public string DubMaleSpeaker { get; set; } = "javier";

    /// <summary>
    /// How loud the original stays under the dubbed voice (1 = as it is). 0.06 is 24 dB down: the original is also a
    /// voice, and a voice under a voice needs more room than the 20 dB that is enough for music under speech.
    /// </summary>
    public double DubOriginalVolume { get; set; } = 0.06;

    /// <summary>The most a spoken sentence is sped up to fit the time of the original one.</summary>
    public double DubMaximumSpeed { get; set; } = 1.35;

    public IReadOnlyList<string> Languages => TranslateTo
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(PlatformVideoCaptionEntity.IsTranslation).Distinct().ToList();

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
            throw WorkersAiError.From(response.StatusCode, body, DateTimeOffset.UtcNow);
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

/// <summary>The video this instance is captioning right now, for the progress the library shows.</summary>
public sealed class VideoCaptionActivity
{
    private readonly Lock gate = new();
    private (Guid VideoId, DateTimeOffset StartedAt, string Language)? current;

    public (Guid VideoId, DateTimeOffset StartedAt, string Language)? Current
    {
        get { lock (gate) return current; }
    }

    public void Start(Guid videoId, DateTimeOffset at, string language = PlatformVideoCaptionEntity.Portuguese)
    {
        lock (gate) current = (videoId, at, language);
    }

    public void Stop(Guid videoId)
    {
        lock (gate)
        {
            if (current?.VideoId == videoId) current = null;
        }
    }

    private (DateTimeOffset ResumeAt, bool Daily)? held;

    /// <summary>Workers AI said "not now": the whole queue waits until <c>ResumeAt</c>; <c>Daily</c>: the free allocation of the day is used up.</summary>
    public (DateTimeOffset ResumeAt, bool Daily)? Held
    {
        get { lock (gate) return held; }
    }

    public void Hold(DateTimeOffset resumeAt, bool daily)
    {
        lock (gate) held = (resumeAt, daily);
    }

    public void Release()
    {
        lock (gate) held = null;
    }
}

/// <summary>
/// One video: <paramref name="Status"/> is None, Queued, Running, Ready, Disabled (made, turned off), Empty (no speech) or Failed;
/// <paramref name="HasCaptions"/> says whether there are subtitles to show (old ones stay while new ones are made).
/// </summary>
public sealed record VideoCaptionState(
    string Status, bool HasCaptions, string? Error, DateTimeOffset? UpdatedAt, bool Configured,
    IReadOnlyList<VideoCaptionTranslation> Translations,
    IReadOnlyList<VideoDubState> Dubs);

/// <summary>The subtitles of one video in another language; <paramref name="Revised"/>: corrected by a person.</summary>
public sealed record VideoCaptionTranslation(
    string Language, string Label, string Status, bool HasCaptions, string? Error, bool Revised, string? Engine);

/// <summary>One thing for the queue to do: the Portuguese subtitles of a video, or their translation to a language.</summary>
public sealed record CaptionJob(Guid VideoId, string Language);

/// <summary>An item put at the front of the queue, and when: the first one put there goes first.</summary>
public sealed record FrontJob(CaptionJob Job, DateTimeOffset At);

/// <summary>How far the translations to one language are.</summary>
public sealed record CaptionTranslationProgress(string Language, string Label, int Ready, int Queued, int Failed);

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
    DateTimeOffset? CurrentSince,
    string? CurrentLanguage,
    IReadOnlyList<CaptionTranslationProgress> Translations,
    // Workers AI said "not now": the queue waits until then; daily: the free allocation of the day is used up
    DateTimeOffset? HeldUntil = null,
    bool HeldDaily = false);

/// <summary>Gives every ready video its subtitles, one at a time, while the transcription is configured.</summary>
public sealed class VideoCaptionWorker(IServiceScopeFactory scopes, VideoCaptionActivity activity, ILogger<VideoCaptionWorker> logger) : BackgroundService
{
    public static readonly TimeSpan IdleInterval = TimeSpan.FromMinutes(1);
    /// <summary>A pause between two videos: the queue goes slowly on purpose, so the machine never feels it.</summary>
    public static readonly TimeSpan BetweenVideos = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan BetweenTranslations = TimeSpan.FromSeconds(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = IdleInterval;
            // the wait for Workers AI is over: the panel stops saying so (a new "not now" says it again)
            activity.Release();
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<VideoCaptionProcessor>();
                var dubs = scope.ServiceProvider.GetRequiredService<VideoDubProcessor>();
                var paused = await processor.IsPausedAsync(stoppingToken);
                // "Passar na frente": what the operation put at the front goes before the rest, subtitles or dub alike
                var frontCaption = paused ? null : await processor.FrontAsync(stoppingToken);
                var frontDub = paused ? null : await dubs.FrontAsync(stoppingToken);
                if (frontDub is not null && (frontCaption is null || frontDub.At < frontCaption.At))
                {
                    await dubs.DubAsync(frontDub.Job.VideoId, frontDub.Job.Language, stoppingToken);
                    wait = BetweenVideos;
                }
                else if ((frontCaption?.Job ?? await processor.NextAsync(stoppingToken)) is { } job)
                {
                    if (job.Language == PlatformVideoCaptionEntity.Portuguese)
                    {
                        await processor.CaptionAsync(job.VideoId, stoppingToken);
                        wait = BetweenVideos;
                    }
                    else
                    {
                        // a translation is one small request: no need to rest between two of them
                        await processor.TranslateAsync(job.VideoId, job.Language, stoppingToken);
                        wait = BetweenTranslations;
                    }
                }
                else if (!paused)
                {
                    // nothing to caption or translate: a dub someone asked for
                    if (await dubs.NextAsync(stoppingToken) is { } dub)
                    {
                        await dubs.DubAsync(dub.VideoId, dub.Language, stoppingToken);
                        wait = BetweenVideos;
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (WorkersAiLimitException limit)
            {
                // one line for the whole queue, not one per video: everything waits and goes on by itself
                var now = DateTimeOffset.UtcNow;
                wait = limit.ResumeAt > now ? limit.ResumeAt - now : IdleInterval;
                activity.Hold(now + wait, limit.Daily);
                logger.LogWarning(
                    limit.Daily
                        ? "Workers AI: the free allocation of the day is used up; subtitles, translations and dubs wait until {ResumeAt}"
                        : "Workers AI: too many requests; subtitles, translations and dubs wait until {ResumeAt}",
                    limit.ResumeAt);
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
