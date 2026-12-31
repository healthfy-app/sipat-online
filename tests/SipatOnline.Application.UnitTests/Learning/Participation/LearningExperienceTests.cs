using SipatOnline.Learning.Application.Observation;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Application.UnitTests.Learning.Participation;

public sealed class LearningExperienceTests
{
    private readonly ParticipationScene scene = new();

    [Fact]
    public void The_extras_are_listed_and_never_counted()
    {
        var day = ParticipationScene.Day(
            ParticipationScene.Lesson(duration: 100_000, progress: scene.Watched(95_000)),
            ParticipationScene.Lesson(duration: 300_000, progress: scene.Watched(100_000, 300_000)),
            ParticipationScene.Lesson("youtube:abc123", 900_000, isBonus: true));

        var experience = LearningExperience.Of(day);

        Assert.Equal(3, experience.Lessons.Count);
        var track = experience.Track;
        // 195 of 400 seconds, with one of the two videos finished
        Assert.Equal((2, 1, 48, 400_000L), (track.LessonCount, track.CompletedLessonCount, track.ProgressPercentage, track.DurationMilliseconds));
        Assert.Equal((true, "YouTube", "abc123"), (experience.Lessons[2].IsBonus, experience.Lessons[2].Provider, experience.Lessons[2].ExternalId));
    }

    [Fact]
    public void A_video_no_one_opened_yet_is_at_its_start()
    {
        var lesson = Assert.Single(LearningExperience.Of(ParticipationScene.Day(ParticipationScene.Lesson())).Lessons);

        Assert.Equal((0L, 0, 0L, false, (DateTimeOffset?)null),
            (lesson.LastPlaybackPositionMilliseconds, lesson.WatchedPercentage, lesson.WatchedMilliseconds, lesson.IsCompleted, lesson.CompletedAt));
        Assert.Null(lesson.Provider);
    }

    /// <summary>The picture is the same: a participant opens it by the video of their day, the operation by the one of its library.</summary>
    [Fact]
    public void Each_video_has_its_own_picture()
    {
        var videoId = Guid.NewGuid();
        var ours = ParticipationScene.Lesson(LessonReference.For(videoId, VideoProvider.Sipat, null));
        var pictured = ours with { PictureUpdatedAt = DateTimeOffset.FromUnixTimeMilliseconds(1234) };

        Assert.Equal($"/api/learning/lessons/{ours.Id:D}/thumbnail?v=1234", LessonPicture.Address(pictured, ParticipantDoor.Instance));
        Assert.Equal($"/api/platform/catalog/videos/{videoId:D}/thumbnail?v=1234", LessonPicture.Address(pictured, OperationDoor.Instance));
        Assert.All<IDayDoor>([ParticipantDoor.Instance, OperationDoor.Instance], door =>
        {
            Assert.Null(LessonPicture.Address(ours, door));
            Assert.Equal("https://i.ytimg.com/vi/abc123/hqdefault.jpg", LessonPicture.Address(ParticipationScene.Lesson("youtube:abc123"), door));
            Assert.Null(LessonPicture.Address(ParticipationScene.Lesson("vimeo:123"), door));
        });
    }

    [Fact]
    public void A_cover_changes_address_when_it_changes()
    {
        var courseId = Guid.NewGuid();
        var day = ParticipationScene.Day(ParticipationScene.Lesson()) with
        {
            Training = new DayTraining("SIPAT 2027", ParticipationScene.Now, ParticipationScene.Now.AddDays(5), "Published",
                new DayCover(courseId, DateTimeOffset.FromUnixTimeMilliseconds(99))),
        };

        var track = LearningExperience.Of(day).Track;

        Assert.Equal($"/api/learning/tracks/{day.TrackId:D}/training-cover?v=99", track.SipatCoverUrl);
        Assert.Equal($"/api/platform/catalog/courses/{courseId:D}/cover?v=99", LearningExperience.Of(day, OperationDoor.Instance).Track.SipatCoverUrl);
        Assert.Equal(("SIPAT 2027", "Published", ParticipationScene.Now.AddDays(5)), (track.SipatTitle, track.SipatStatus, track.SipatEndsAt));
    }

    [Fact]
    public void A_day_without_pictures_nor_training_says_nothing_of_them()
    {
        var track = LearningExperience.Of(ParticipationScene.Day()).Track;

        Assert.Equal(((string?)null, (string?)null), (track.SipatCoverUrl, track.SipatTitle));
        Assert.Equal((0, 0, 0), (track.LessonCount, track.CompletedLessonCount, track.ProgressPercentage));
    }
}
