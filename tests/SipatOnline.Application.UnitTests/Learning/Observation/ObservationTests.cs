using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Learning.Participation;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.Observation;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Tests.Learning;

namespace SipatOnline.Application.UnitTests.Learning.Observation;

/// <summary>A company's days as the operation looks at them: what its participants have now, of nobody in particular.</summary>
public sealed class ObservationTests
{
    private static readonly DateOnly Tomorrow = ParticipationScene.Today.AddDays(1);

    [Fact]
    public async Task The_home_is_the_participants_with_the_closed_days_closed()
    {
        var scene = new ObservationScene();
        var open = scene.PutOut(lessons: ParticipationScene.Lesson());
        var closed = scene.PutOut(opensOn: Tomorrow, lessons: ParticipationScene.Lesson());

        var home = (await scene.HomeAsync()).Value;

        Assert.Equal([(open.TrackId, false), (closed.TrackId, true)], home.Tracks.Select(track => (track.Id, track.IsLocked)));
        Assert.Equal([(open.TrackId, 1), (closed.TrackId, 0)], home.Experiences.Select(day => (day.Track.Id, day.Lessons.Count)));
        // the covers come by the operation's own catalog: the participants' addresses are closed to it
        Assert.All(home.Tracks, track => Assert.StartsWith("/api/platform/catalog/courses/", track.SipatCoverUrl, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_training_that_left_the_participants_lists_is_not_here_either()
    {
        var ended = ParticipationScene.Now.AddDays(-1);
        var withTerm = new ObservationScene { Term = ParticipationScene.WithTerm };
        var gone = withTerm.PutOut(endsAt: ended, lessons: ParticipationScene.Lesson());
        var without = new ObservationScene();
        var kept = without.PutOut(endsAt: ended, lessons: ParticipationScene.Lesson());

        Assert.Empty((await withTerm.HomeAsync()).Value.Tracks);
        Assert.Equal(ObservationErrors.DayNotFound, (await withTerm.DayAsync(gone.TrackId)).Error);
        Assert.Equal(kept.TrackId, Assert.Single((await without.HomeAsync()).Value.Tracks).Id);
    }

    [Fact]
    public async Task A_day_that_did_not_open_is_told_and_gives_nothing_of_what_is_inside()
    {
        var scene = new ObservationScene { Games = QuizBetweenVideos() };
        var lesson = ParticipationScene.Lesson();
        var closed = scene.PutOut(opensOn: Tomorrow, lessons: lesson);

        var day = (await scene.DayAsync(closed.TrackId)).Value;

        Assert.Equal((true, 0), (day.Track.IsLocked, day.Lessons.Count));
        Assert.Equal(ProgramDayErrors.Closed(Tomorrow), (await scene.GamesAsync(closed.TrackId)).Error);
        Assert.Equal(ProgramDayErrors.Closed(Tomorrow), (await scene.VideoAsync(closed.TrackId, lesson.Id)).Error);
    }

    [Fact]
    public async Task The_games_are_the_days_with_none_played_and_only_when_the_plan_has_them()
    {
        var with = new ObservationScene { Games = QuizBetweenVideos() };
        var outOfPlan = new ObservationScene { Games = QuizBetweenVideos(), PlanHasGames = false };
        var withNone = new ObservationScene();
        var day = with.PutOut(lessons: ParticipationScene.Lesson());

        var games = (await with.GamesAsync(day.TrackId)).Value;

        Assert.Equal(day.RevisionId, games.RevisionId);
        Assert.Null(Assert.Single(games.Items).Outcome);
        Assert.Empty((await outOfPlan.GamesAsync(outOfPlan.PutOut(lessons: ParticipationScene.Lesson()).TrackId)).Value.Items);
        Assert.Empty((await withNone.GamesAsync(withNone.PutOut(lessons: ParticipationScene.Lesson()).TrackId)).Value.Items);
    }

    [Fact]
    public async Task A_video_plays_by_the_operations_library()
    {
        var video = new PlayableVideo(Guid.NewGuid(), true, "video/mp4", 60_000, HasSd480: true, HasFhd1080: false);
        var scene = new ObservationScene { Videos = new FakePlayableVideos(video) { Languages = new([CaptionLanguages.SignLanguage, "es"], ["es"]) } };
        var lesson = ParticipationScene.Lesson(LessonReference.For(video.Id, VideoProvider.Sipat, null));
        var day = scene.PutOut(lessons: lesson);

        var media = (await scene.VideoAsync(day.TrackId, lesson.Id)).Value;

        var root = $"/api/platform/catalog/videos/{video.Id:D}";
        Assert.Equal([$"{root}/file?via=server", $"{root}/file?quality=480p&via=server"], media.Sources.Select(source => source.FallbackUrl));
        Assert.Equal($"{root}/captions/es", Assert.Single(media.Captions!).Url);
        Assert.Equal((Url: $"{root}/dubs/es", FallbackUrl: $"{root}/dubs/es?via=server"), Assert.Single(media.AudioTracks!.Select(track => (track.Url, track.FallbackUrl))));
        Assert.Equal($"{root}/captions/libras", media.SignLanguageUrl);
    }

    [Fact]
    public async Task What_the_day_does_not_play_is_refused_as_it_is_to_the_participants()
    {
        var scene = new ObservationScene();
        var extra = ParticipationScene.Lesson("youtube:abc123", isBonus: true);
        var day = scene.PutOut(lessons: extra);

        Assert.Equal(BonusLessonErrors.Refused, (await scene.VideoAsync(day.TrackId, extra.Id)).Error);
        Assert.Equal(LearningErrors.LessonNotFound, (await scene.VideoAsync(day.TrackId, Guid.NewGuid())).Error);
        Assert.Equal(ObservationErrors.DayNotFound, (await scene.VideoAsync(Guid.NewGuid(), extra.Id)).Error);
    }

    [Fact]
    public async Task Only_the_operation_looks_and_only_inside_a_company()
    {
        var administrator = new ObservationScene { Who = FakeCurrentActor.Administrator };
        var day = administrator.PutOut(lessons: ParticipationScene.Lesson());

        Assert.Equal(LearningErrors.OperationOnly, (await administrator.HomeAsync()).Error);
        Assert.Equal(LearningErrors.OperationOnly, (await administrator.DayAsync(day.TrackId)).Error);
        Assert.Equal(LearningErrors.OperationOnly, (await administrator.GamesAsync(day.TrackId)).Error);
        Assert.Equal(LearningErrors.OperationOnly, (await administrator.VideoAsync(day.TrackId, day.Lessons[0].Id)).Error);
        Assert.Equal(LearningErrors.TenantRequired, (await new ObservationScene { Inside = false }.HomeAsync()).Error);
    }

    private static DeliveredGames QuizBetweenVideos()
    {
        var quiz = MadeUpGames.Quiz(1);
        return new DeliveredGames(new LearningContentSnapshot(true, [quiz], [new SnapshotGame(quiz.Id, 1)], []), new HashSet<Guid>());
    }
}
