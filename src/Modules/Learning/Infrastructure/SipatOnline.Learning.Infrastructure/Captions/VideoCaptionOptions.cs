using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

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

    /// <summary>With nothing to make, the queue is looked at again after this long.</summary>
    public TimeSpan IdleInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>A pause between two videos: the queue goes slowly on purpose, so the machine never feels it.</summary>
    public TimeSpan BetweenVideos { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>A translation is one small request: hardly a rest between two of them.</summary>
    public TimeSpan BetweenTranslations { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>How long everything waits when Workers AI says too many requests came at once.</summary>
    public TimeSpan BurstWait { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>How long the signed link ffmpeg reads the sound of a video from lasts.</summary>
    public TimeSpan SoundLinkLasts { get; set; } = TimeSpan.FromHours(1);

    /// <summary>The most one piece of audio takes to be written down.</summary>
    public TimeSpan SpeechTimeout { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>The most one batch of sentences takes to be translated.</summary>
    public TimeSpan TranslationTimeout { get; set; } = TimeSpan.FromMinutes(3);

    /// <summary>The most the government's translator takes for one sentence.</summary>
    public TimeSpan LibrasTimeout { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>The most one sentence takes to be spoken.</summary>
    public TimeSpan VoiceTimeout { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>The open model on Workers AI that translates the subtitles (same account and token).</summary>
    public string TranslationModel { get; set; } = "@cf/meta/llama-3.3-70b-instruct-fp8-fast";

    /// <summary>
    /// The languages every new Portuguese subtitle is translated to by itself, separated by commas ("es", "es,en,libras").
    /// "libras" is the one that costs nothing: the government's translator makes it (see <see cref="SignLanguageCatchUp"/>).
    /// Empty: only what is asked for in the library is translated.
    /// </summary>
    public string TranslateTo { get; set; } = "es,libras";

    /// <summary>The government's translator from Portuguese to the signs of Libras (VLibras).</summary>
    public string LibrasTranslatorUrl { get; set; } = "https://traducao2.vlibras.gov.br/translate";

    /// <summary>The pause between two sentences asked of it: it limits the requests of one address.</summary>
    public TimeSpan LibrasPace { get; set; } = TimeSpan.FromMilliseconds(250);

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
        .Where(CaptionLanguages.IsTranslation).Distinct().ToList();

    public bool Enabled => !string.IsNullOrWhiteSpace(AccountId) && !string.IsNullOrWhiteSpace(ApiToken);

    public CaptionQueueSettings Queue => new(Enabled, RetryAfter, MaximumAttempts, AutoCaption, Languages);

    public QueuePace Pace => new(IdleInterval, BetweenVideos, BetweenTranslations);

    public bool IsValid => MaximumAttempts > 0 && DubMaximumSpeed >= 1 && DubOriginalVolume >= 0 && Times.All(time => time > TimeSpan.Zero);

    private TimeSpan[] Times =>
    [
        PieceLength, RetryAfter, IdleInterval, BetweenVideos, BetweenTranslations, BurstWait, SoundLinkLasts,
        SpeechTimeout, TranslationTimeout, LibrasTimeout, VoiceTimeout, LibrasPace
    ];
}
