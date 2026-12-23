using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Participation;

public sealed class AssignedTrackTests
{
    private static readonly DateOnly Tomorrow = ParticipationScene.Today.AddDays(1);

    [Fact]
    public async Task A_day_of_theirs_comes_with_its_videos()
    {
        var scene = new ParticipationScene();
        var day = scene.Give(lessons: ParticipationScene.Lesson());

        var told = (await Get(scene, day.TrackId)).Value;

        Assert.False(told.Track.IsLocked);
        Assert.Equal(day.Lessons[0].Id, Assert.Single(told.Lessons).Id);
    }

    [Fact]
    public async Task One_that_did_not_open_says_so_and_goes_without_its_videos_until_midnight()
    {
        var scene = new ParticipationScene();
        var day = scene.Give(opensOn: Tomorrow, lessons: ParticipationScene.Lesson());

        var closed = (await Get(scene, day.TrackId)).Value;
        Assert.True(closed.Track.IsLocked);
        Assert.Equal((1, Tomorrow), (closed.Track.LessonCount, closed.Track.OpensOn));
        Assert.Empty(closed.Lessons);

        // midnight in Brasília
        scene.Clock.Now = Brasilia.StartOf(Tomorrow);
        Assert.Single((await Get(scene, day.TrackId)).Value.Lessons);
    }

    [Fact]
    public async Task One_that_is_not_theirs_or_ended_is_refused()
    {
        var scene = new ParticipationScene { Term = ParticipationScene.WithTerm };
        var ended = scene.Give(endsAt: ParticipationScene.Now.AddDays(-1));

        Assert.Equal(LearningErrors.AssignedTrackNotFound, (await Get(scene, Guid.NewGuid())).Error);
        Assert.Equal(TrainingWindowErrors.Ended, (await Get(scene, ended.TrackId)).Error);
    }

    private static Task<Result<LearningExperience>> Get(ParticipationScene scene, Guid trackId) =>
        new GetAssignedTrack(scene.Tracks, scene.Clock).HandleAsync(new(trackId), CancellationToken.None);
}
