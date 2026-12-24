using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Tests.Learning;

namespace SipatOnline.Domain.UnitTests.Learning.Distribution;

/// <summary>How a day the company already has becomes what its training has now, and what people did in it is not lost.</summary>
public sealed class DayPlanTests
{
    private readonly PlatformCourseVideo first = DayScene.House("Abertura");
    private readonly PlatformCourseVideo second = DayScene.House("Altura");
    private readonly PlatformCourseVideo third = DayScene.House("Resgate");

    [Fact]
    public void A_day_nobody_started_has_its_lessons_written_again_only_when_its_videos_changed()
    {
        var day = DayScene.Delivered([first, second]);
        var next = DayScene.Content([second, third]);

        var same = DayPlan.Again(day, DayScene.Content([first, second], new CourseModulePlacement(DayScene.Quiz, 1)));
        var changed = DayPlan.Again(day, next);

        Assert.Null(same.Lessons);
        Assert.Equal([day.Lessons[0].Id], changed.Lessons!.Removed);
        Assert.Empty(changed.Lessons.Aside);
        // the video that stays is still the lesson an open page knows, with what the training has of it now
        Assert.Equal([new LessonPlace(day.Lessons[1].Id, next.Lessons[0]), new LessonPlace(null, next.Lessons[1])], changed.Lessons.Places);
        Assert.Empty(same.Answers.Concat(changed.Answers));
    }

    [Fact]
    public void With_the_same_video_twice_in_a_day_nobody_started_every_lesson_is_a_new_one()
    {
        var day = DayScene.Delivered([first, first]);
        var next = DayScene.Content([first]);

        var lessons = DayPlan.Again(day, next).Lessons!;

        Assert.Equal(day.Lessons.Select(lesson => lesson.Id), lessons.Removed);
        Assert.Equal([new LessonPlace(null, next.Lessons[0])], lessons.Places);
    }

    [Fact]
    public void A_video_that_stays_keeps_its_lesson_wherever_it_goes_and_only_the_new_one_is_written()
    {
        var day = DayScene.Delivered([first, second]);
        var next = DayScene.Content([third, second, first]);

        var lessons = DayPlan.Around(day, next, DayScene.NoWork)!.Lessons!;

        Assert.Equal([new LessonPlace(null, next.Lessons[0]), new LessonPlace(day.Lessons[1].Id, null), new LessonPlace(day.Lessons[0].Id, null)],
            lessons.Places);
        Assert.Empty(lessons.Removed.Concat(lessons.Aside));
    }

    [Fact]
    public void A_video_taken_out_leaves_and_its_lesson_is_kept_aside_only_when_someone_watched_it()
    {
        var day = DayScene.Delivered([first, second, third]);
        var next = DayScene.Content([first]);
        var work = DayScene.NoWork with { Watched = new HashSet<Guid> { day.Lessons[2].Id } };

        var lessons = DayPlan.Around(day, next, work)!.Lessons!;

        Assert.Equal([day.Lessons[1], day.Lessons[2]], DayPlan.Leaving(day, next));
        Assert.Equal([day.Lessons[1].Id], lessons.Removed);
        Assert.Equal([day.Lessons[2].Id], lessons.Aside);
        Assert.Equal([new LessonPlace(day.Lessons[0].Id, null)], lessons.Places);
    }

    [Fact]
    public void A_video_that_comes_back_has_the_lesson_it_left_with()
    {
        var left = new PublishedLesson(Guid.NewGuid(), LessonReference.For(third), false, 1);

        var change = DayPlan.Around(DayScene.Delivered([first]), DayScene.Content([first, third]), DayScene.NoWork with { Aside = [left] });

        Assert.Equal(new LessonPlace(left.Id, null), change!.Lessons!.Places[1]);
    }

    [Fact]
    public void An_extra_that_stays_takes_what_the_course_has_now()
    {
        var day = DayScene.Delivered([first, DayScene.Extra("abc")]);
        var next = DayScene.Content([first, second, DayScene.Extra("abc") with { Title = "Outro nome" }]);

        var places = DayPlan.Around(day, next, DayScene.NoWork)!.Lessons!.Places;

        Assert.Equal(new LessonPlace(day.Lessons[1].Id, next.Lessons[2]), places[2]);
    }

    [Fact]
    public void Where_only_the_games_changed_the_lessons_stay_and_the_answers_follow_their_game()
    {
        var day = DayScene.Delivered([first, second], new CourseModulePlacement(DayScene.Quiz, 1), new CourseModulePlacement(DayScene.Puzzle, 2));
        var next = DayScene.Content([first, second], new CourseModulePlacement(DayScene.Puzzle, 1), new CourseModulePlacement(DayScene.Quiz, 2));

        var change = DayPlan.Around(day, next, DayScene.NoWork with { Answered = ["placement-0"] })!;

        Assert.Null(change.Lessons);
        Assert.Equal([("placement-0", "placement-1"), ("placement-1", "placement-0")], change.Answers);
    }

    [Fact]
    public void A_day_that_did_not_change_or_cannot_be_followed_stays_as_it_is()
    {
        var was = DayScene.Content([first, second]);
        var (day, next) = (DayScene.Delivered(was), DayScene.Content([second, first]));

        Assert.NotNull(DayPlan.Around(day, next, DayScene.NoWork));
        Assert.Null(DayPlan.Around(day with { HoldsContent = true }, was, DayScene.NoWork));
        // what was frozen cannot be read
        Assert.Null(DayPlan.Around(day with { Content = null }, next, DayScene.NoWork));
        // the same video twice, before or now
        Assert.Null(DayPlan.Around(DayScene.Delivered([first, first]), next, DayScene.NoWork));
        Assert.Null(DayPlan.Around(day, DayScene.Content([second, second]), DayScene.NoWork));
        // a video that cannot be a lesson
        Assert.Null(DayPlan.Around(day, DayScene.Content([second, first with { Title = " " }]), DayScene.NoWork));
    }
}
