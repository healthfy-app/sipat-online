using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Captions;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Application.UnitTests.Learning.Captions;

/// <summary>The queue that makes the subtitles, the translations and the dubs, with who hears, translates and speaks in memory.</summary>
internal sealed class CaptionScene
{
    public static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    public static readonly QueuePace Pace = new(
        Idle: TimeSpan.FromMinutes(1), BetweenVideos: TimeSpan.FromSeconds(30), BetweenTranslations: TimeSpan.FromSeconds(5));

    public CaptionQueueSettings Settings { get; init; } = new(
        Configured: true, RetryAfter: TimeSpan.FromHours(1), MaximumAttempts: 3, AutoCaption: true, Languages: ["es", CaptionLanguages.SignLanguage]);

    public SteppedClock Clock { get; } = new(Now);

    public FakeCaptions Captions { get; } = new();

    public FakeDubs Dubs { get; } = new();

    public FakeCaptionEngines Engines { get; } = new();

    public FakeDubStudio Studio { get; } = new();

    public FakeVideoPeople People { get; } = new();

    public FakeVideoCasts Casts { get; } = new();

    /// <summary>The files saved and deleted in the storage.</summary>
    public List<string> Files { get; } = [];

    public FakeCaptionLog Log { get; } = new();

    public VideoCaptionActivity Activity { get; } = new();

    public QueueHead Head => new(new CaptionQueue(Captions, Settings, Clock), new DubQueue(Dubs, Settings, Clock));

    public QueueTry Tries => new(Activity, Clock);

    public CaptionMaking Captioning => new(Engines, Engines, new CaptionResults(Captions, Captions, Settings, Clock), Tries, Log);

    public DubMaking Dubbing => new(
        Studio, new DubCasting(Casts, People, Log), new DubResults(Dubs, new FakeVideoStorage(journal: Files), Clock),
        new DubSettings(MaximumSpeed: 1.5), Tries, Log);

    public CaptionTurn Turn => new(Head, Captioning, Dubbing, Pace, new QueueHolding(Activity, Pace, Log, Clock));

    public CaptionStates States => new(Captions, Casts, Settings, Activity);

    public LibraryCaptionProgress Progress => new(Captions, Captions, Settings, Activity, Clock);
}
