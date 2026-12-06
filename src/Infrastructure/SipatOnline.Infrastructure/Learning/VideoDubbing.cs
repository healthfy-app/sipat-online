using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>
/// The dubbed sound of a video in one language: one audio file (the voice over the original, turned down), stored
/// beside the video. The picture is never touched; the player plays this file in step with it.
/// </summary>
public sealed class PlatformVideoDubEntity
{
    public const string Ready = "Ready";
    public const string Failed = "Failed";
    public const string Queued = "Queued";

    public Guid VideoId { get; set; }

    public string Language { get; set; } = "es";

    public string Status { get; set; } = Queued;

    public string? Error { get; set; }

    public int Attempts { get; set; }

    /// <summary>The voice that spoke it.</summary>
    public string? Speaker { get; set; }

    /// <summary>The voice asked for: "female" or "male" (null: the one of every dub so far, a woman's).</summary>
    public string? Voice { get; set; }

    public const string Female = "female";
    public const string Male = "male";

    /// <summary>What was asked, as one of the two voices: anything but "male" is the woman's.</summary>
    public static string VoiceOf(string? asked) => string.Equals(asked?.Trim(), Male, StringComparison.OrdinalIgnoreCase) ? Male : Female;

    /// <summary>How many characters were spoken: what the voice is billed by.</summary>
    public int Characters { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>When the operation put it at the front of the queue; counts only while not older than <see cref="UpdatedAt"/>.</summary>
    public DateTimeOffset? PrioritizedAt { get; set; }

    /// <summary>The stored file of a dub; null for a language with none.</summary>
    public static VideoRendition? RenditionOf(string language) => language == "es" ? VideoRendition.DubEs : null;
}

public sealed class PlatformVideoDubEntityConfiguration : IEntityTypeConfiguration<PlatformVideoDubEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoDubEntity> builder)
    {
        builder.ToTable("PlatformVideoDubs", "learning");
        builder.HasKey(dub => new { dub.VideoId, dub.Language });
        builder.Property(dub => dub.Language).HasMaxLength(16).IsRequired();
        builder.Property(dub => dub.Status).HasMaxLength(16).IsRequired();
        builder.Property(dub => dub.Error).HasMaxLength(500);
        builder.Property(dub => dub.Speaker).HasMaxLength(40);
        builder.Property(dub => dub.Voice).HasMaxLength(16);
        builder.HasOne<PlatformCourseVideoEntity>()
            .WithMany()
            .HasForeignKey(dub => dub.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>One spoken sentence in the dub: its file, when it starts and how much faster it is played to fit.</summary>
public sealed record DubClip(string Path, double Start, double Tempo);

/// <summary>Where each spoken sentence goes, so the voice keeps to the picture.</summary>
public static class DubTiming
{
    /// <summary>The breath between two sentences.</summary>
    private const double Gap = 0.05;

    /// <summary>
    /// Each sentence starts where the original one does. One that is longer than its room (until the next sentence
    /// starts) is played faster, up to <paramref name="maximumSpeed"/>; what still does not fit pushes the next one.
    /// </summary>
    public static IReadOnlyList<(double Start, double Tempo)> Plan(
        IReadOnlyList<CaptionSentence> sentences, IReadOnlyList<double> durations, double maximumSpeed)
    {
        var plan = new List<(double, double)>(sentences.Count);
        var cursor = 0.0;
        for (var index = 0; index < sentences.Count; index++)
        {
            var start = Math.Max(sentences[index].Start, cursor);
            var until = index < sentences.Count - 1 ? sentences[index + 1].Start : double.MaxValue;
            var room = until - start - Gap;
            var tempo = room <= 0 ? maximumSpeed : Math.Clamp(durations[index] / room, 1.0, maximumSpeed);
            plan.Add((start, tempo));
            cursor = start + durations[index] / tempo + Gap;
        }

        return plan;
    }

    /// <summary>The ffmpeg filter that lowers the original (input 0) and lays every clip (inputs 1..n) on it.</summary>
    public static string Filter(IReadOnlyList<DubClip> clips, double originalVolume)
    {
        const string Shape = "aresample=44100,aformat=sample_fmts=fltp:channel_layouts=stereo";
        var filter = new StringBuilder();
        filter.Append(CultureInfo.InvariantCulture, $"[0:a]{Shape},volume={originalVolume:0.###}[bg];");
        for (var index = 0; index < clips.Count; index++)
        {
            var delay = (long)Math.Round(clips[index].Start * 1000);
            filter.Append(CultureInfo.InvariantCulture, $"[{index + 1}:a]{Shape},atempo={clips[index].Tempo:0.###},adelay={delay}:all=1[d{index}];");
        }

        filter.Append("[bg]");
        for (var index = 0; index < clips.Count; index++) filter.Append(CultureInfo.InvariantCulture, $"[d{index}]");
        filter.Append(CultureInfo.InvariantCulture, $"amix=inputs={clips.Count + 1}:duration=first:normalize=0:dropout_transition=0[out]");
        return filter.ToString();
    }
}

/// <summary>Who speaks a sentence. One voice engine today (Aura-2 on Workers AI); another plugs in here.</summary>
public interface ISpeechSynthesizer
{
    /// <summary>The name of the speaker behind a voice ("female" or "male").</summary>
    string SpeakerOf(string voice);

    /// <summary>Writes the <paramref name="text"/> spoken by <paramref name="speaker"/> to <paramref name="path"/> as mp3.</summary>
    Task SynthesizeAsync(string text, string language, string speaker, string path, CancellationToken cancellationToken);
}

/// <summary>Speaks with Deepgram Aura-2 on Cloudflare Workers AI: the account and the token the subtitles already use.</summary>
public sealed class WorkersAiSpeechSynthesizer(HttpClient http, VideoCaptionOptions options) : ISpeechSynthesizer
{
    public string SpeakerOf(string voice) => voice == PlatformVideoDubEntity.Male ? options.DubMaleSpeaker : options.DubSpeaker;

    public async Task SynthesizeAsync(string text, string language, string speaker, string path, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://api.cloudflare.com/client/v4/accounts/{Uri.EscapeDataString(options.AccountId)}/ai/run/@cf/deepgram/aura-2-{language}")
        {
            Content = JsonContent.Create(new { text, speaker, encoding = "mp3" })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiToken);
        using var response = await http.SendAsync(request, cancellationToken);
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = Encoding.UTF8.GetString(bytes);
            throw WorkersAiError.From(response.StatusCode, body, DateTimeOffset.UtcNow);
        }

        // the sound itself, or (some gateways) a JSON envelope with it in base64
        if (response.Content.Headers.ContentType?.MediaType == "application/json")
        {
            using var envelope = JsonDocument.Parse(bytes);
            var audio = envelope.RootElement.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Object
                && result.TryGetProperty("audio", out var encoded) ? encoded.GetString() : null;
            bytes = string.IsNullOrEmpty(audio)
                ? throw new InvalidOperationException("A voz não devolveu áudio.")
                : Convert.FromBase64String(audio);
        }

        if (bytes.Length == 0) throw new InvalidOperationException("A voz não devolveu áudio.");
        await File.WriteAllBytesAsync(path, bytes, cancellationToken);
    }
}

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

/// <summary>The dub of one video in one language; <paramref name="HasAudio"/>: there is sound to play (old, while a new one is made).</summary>
public sealed record VideoDubState(string Language, string Label, string Status, bool HasAudio, string? Error, string? Speaker, string Voice);
