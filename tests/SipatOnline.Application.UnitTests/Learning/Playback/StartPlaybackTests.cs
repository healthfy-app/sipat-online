using SipatOnline.Application.UnitTests.Learning.Participation;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Playback;

public sealed class StartPlaybackTests
{
    [Fact]
    public async Task A_video_of_theirs_is_opened_for_them()
    {
        var scene = new ParticipationScene();
        var lesson = scene.GiveLesson(reference: "catalog:abc");
        var player = new Player();

        var session = await new StartPlayback(scene.Lessons, player).HandleAsync(new(lesson.TrackId, lesson.LessonId), CancellationToken.None);

        Assert.Same(Player.Session, session.Value);
        Assert.Equal(("catalog:abc", scene.Participant.Id, lesson.LessonId), Assert.Single(player.Opened));
    }

    [Fact]
    public async Task One_of_a_day_that_did_not_open_is_not()
    {
        var scene = new ParticipationScene();
        var tomorrow = ParticipationScene.Today.AddDays(1);
        var lesson = scene.GiveLesson(opensOn: tomorrow);
        var player = new Player();

        var session = await new StartPlayback(scene.Lessons, player).HandleAsync(new(lesson.TrackId, lesson.LessonId), CancellationToken.None);

        Assert.Equal(ProgramDayErrors.Closed(tomorrow), session.Error);
        Assert.Empty(player.Opened);
    }

    private sealed class Player : IVideoPlaybackProvider
    {
        public static PlaybackSession Session { get; } = new("https://videos.example/a", null, default, Guid.NewGuid(), false);

        public List<(string Reference, Guid Participant, Guid Lesson)> Opened { get; } = [];

        public Task<Result<PlaybackSession>> CreateSessionAsync(
            string providerAssetReference, Guid participantId, Guid lessonId, CancellationToken cancellationToken)
        {
            Opened.Add((providerAssetReference, participantId, lessonId));
            return Task.FromResult(Result<PlaybackSession>.Success(Session));
        }
    }
}
