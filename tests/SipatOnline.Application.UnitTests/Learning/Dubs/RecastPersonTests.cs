using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Dubs;

/// <summary>"Trocar para voz masculina": the voice of one person corrected by hand.</summary>
public sealed class RecastPersonTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    private readonly Guid video = Guid.NewGuid();
    private readonly VideoScene scene = new();
    private readonly FakeDubs dubs;
    private readonly FakeVideoCasts casts;
    private readonly FakeCaptions captions;

    public RecastPersonTests()
    {
        dubs = new FakeDubs(scene.Journal);
        casts = new FakeVideoCasts(scene.Journal);
        captions = new FakeCaptions { Casts = casts };
        captions.Dubs[video] = new DubRow("es", DubStatus.Queued, null, "celeste", DubVoices.Each);
        dubs.Add(new VideoDub(video, "es") { Status = DubStatus.Ready, Speaker = "celeste", Voice = DubVoices.Each });
        casts.Kept[video] = VideoCast.Of(
            video, new HeardPeople([new SpeakingTurn(0, 9, 0), new SpeakingTurn(12, 20, 1)], new Dictionary<int, double> { [0] = 205, [1] = 190 }));
    }

    private RecastPerson Recast => new(casts, dubs, new CaptionChanges(scene.Access, scene.Changes, captions.States), new FixedClock(Now));

    [Fact]
    public async Task The_person_gets_the_other_voice_and_the_dub_is_made_again()
    {
        var changed = await Recast.HandleAsync(new RecastPersonCommand(video, "es", Person: 2, "male"), default);

        Assert.Equal([new VideoDubPerson(1, "female", 0), new VideoDubPerson(2, "male", 12)], Assert.Single(changed.Value.Dubs).People);
        var dub = dubs.Kept[(video, "es")];
        // the old sound plays until the new one
        Assert.Equal((DubStatus.Queued, Now, true), (dub.Status, dub.UpdatedAt, dub.HasAudio));
        Assert.Equal(["begin", "cast:save", "dubs:save", "audit:learning.video_dub.recast", "commit"], scene.Journal);
    }

    [Fact]
    public async Task Somebody_who_is_not_in_the_video_or_a_video_with_no_dub_is_not_found()
    {
        Assert.Equal(DubErrors.PersonNotFound, (await Recast.HandleAsync(new RecastPersonCommand(video, "es", Person: 3, "male"), default)).Error);
        Assert.Equal(DubErrors.PersonNotFound, (await Recast.HandleAsync(new RecastPersonCommand(video, "en", Person: 1, "male"), default)).Error);
        Assert.Equal(DubErrors.PersonNotFound, (await Recast.HandleAsync(new RecastPersonCommand(Guid.NewGuid(), "es", Person: 1, "male"), default)).Error);
        Assert.Empty(scene.Journal);
    }
}
