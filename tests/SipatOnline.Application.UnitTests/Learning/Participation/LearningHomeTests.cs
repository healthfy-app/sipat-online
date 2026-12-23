using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Application.UnitTests.Learning.Participation;

public sealed class LearningHomeTests
{
    private static readonly DateOnly Tomorrow = ParticipationScene.Today.AddDays(1);

    [Fact]
    public async Task The_home_lists_every_day_and_opens_the_ones_that_opened()
    {
        var scene = new ParticipationScene();
        var open = scene.Give(lessons: ParticipationScene.Lesson());
        var closed = scene.Give(opensOn: Tomorrow, lessons: ParticipationScene.Lesson());

        var home = (await Home(scene)).Value;

        Assert.Equal([(open.TrackId, false), (closed.TrackId, true)], home.Tracks.Select(track => (track.Id, track.IsLocked)));
        Assert.Equal([(open.TrackId, 1), (closed.TrackId, 0)], home.Experiences.Select(day => (day.Track.Id, day.Lessons.Count)));
    }

    [Fact]
    public async Task The_days_that_were_missing_are_given_first()
    {
        var scene = new ParticipationScene();

        await Home(scene);
        await List(scene);

        Assert.Equal([scene.Participant, scene.Participant], scene.Late.Given);
    }

    [Fact]
    public async Task Only_the_first_hundred_days_come_with_their_videos()
    {
        var scene = new ParticipationScene();
        for (var day = 0; day < 101; day++) scene.Give(lessons: ParticipationScene.Lesson());

        var home = (await Home(scene)).Value;

        Assert.Equal((101, 100), (home.Tracks.Count, home.Experiences.Count));
    }

    [Fact]
    public async Task A_company_with_a_term_leaves_out_what_ended()
    {
        var scene = new ParticipationScene { Term = ParticipationScene.WithTerm };
        var live = scene.Give(lessons: ParticipationScene.Lesson());
        // the store leaves it out by the freeze it is given; even if it came, the day would not open
        scene.Give(endsAt: ParticipationScene.Now.AddDays(-1), lessons: ParticipationScene.Lesson());

        var home = (await Home(scene)).Value;

        Assert.Equal(new TrainingFreeze(true, Brasilia.StartOf(ParticipationScene.Today)), scene.Days.Freeze);
        Assert.Equal(live.TrackId, Assert.Single(home.Experiences).Track.Id);
    }

    [Fact]
    public async Task The_list_says_of_each_day_what_the_home_says()
    {
        var scene = new ParticipationScene();
        scene.Give(lessons: ParticipationScene.Lesson(progress: scene.Watched(50_000)));
        scene.Give(opensOn: Tomorrow, lessons: ParticipationScene.Lesson());

        Assert.Equal((await Home(scene)).Value.Tracks, (await List(scene)).Value);
        Assert.Equal(TrainingFreeze.None, scene.Days.Freeze);
    }

    [Fact]
    public async Task Only_a_participant_has_a_home()
    {
        var scene = new ParticipationScene { Role = PlatformRoles.ClientAdmin };

        Assert.Equal(LearningErrors.NotParticipant, (await Home(scene)).Error);
        Assert.Equal(LearningErrors.NotParticipant, (await List(scene)).Error);
        Assert.Empty(scene.Late.Given);
    }

    private static Task<Result<LearningHome>> Home(ParticipationScene scene) =>
        new GetLearningHome(scene.Actor, scene.Days, scene.Late, scene.Window, scene.Clock).HandleAsync(new(), CancellationToken.None);

    private static Task<Result<IReadOnlyList<LearningTrackCard>>> List(ParticipationScene scene) =>
        new ListAssignedTracks(scene.Actor, scene.Days, scene.Late, scene.Window, scene.Clock).HandleAsync(new(), CancellationToken.None);
}
