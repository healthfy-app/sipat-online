using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Tests.Learning;

namespace SipatOnline.Domain.UnitTests.Learning.Distribution;

/// <summary>What reaches a day people already follow when only the extras of its course changed.</summary>
public sealed class ExtrasPlanTests
{
    private readonly PlatformCourseVideo opening = DayScene.House("Abertura", DayScene.Quiz);
    private readonly PlatformCourseVideo heights = DayScene.House("Altura", DayScene.Puzzle, DayScene.Quiz);
    private readonly PlatformCourseVideo extra = DayScene.Extra("abc");

    [Fact]
    public void An_extra_put_in_takes_its_place_and_the_answers_inside_the_videos_after_it_go_with_them()
    {
        var day = DayScene.Delivered([opening, heights]);
        var next = DayScene.Content([opening, extra, heights]);

        var change = ExtrasPlan.Of(day, next, DayScene.NoWork with { Answered = ["checkpoint-0-0", "checkpoint-1-0", "placement-0"] })!;

        Assert.Equal([new LessonPlace(day.Lessons[0].Id, null), new LessonPlace(null, next.Lessons[1]), new LessonPlace(day.Lessons[1].Id, null)],
            change.Lessons!.Places);
        // every game of the video that moved, answered so far or not
        Assert.Equal([("checkpoint-1-0", "checkpoint-2-0"), ("checkpoint-1-1", "checkpoint-2-1")], change.Answers);
    }

    [Fact]
    public void An_extra_taken_out_leaves_when_nobody_watched_it()
    {
        var day = DayScene.Delivered([extra, opening]);
        var next = DayScene.Content([opening]);

        var change = ExtrasPlan.Of(day, next, DayScene.NoWork)!;

        Assert.Equal([day.Lessons[0].Id], change.Lessons!.Removed);
        Assert.Equal([("checkpoint-1-0", "checkpoint-0-0")], change.Answers);
        Assert.Null(ExtrasPlan.Of(day, next, DayScene.NoWork with { Watched = new HashSet<Guid> { day.Lessons[0].Id } }));
    }

    [Fact]
    public void An_extra_that_now_has_its_length_starts_to_count_in_the_lesson_it_had()
    {
        var day = DayScene.Delivered([opening, extra]);
        var next = DayScene.Content([opening, DayScene.Extra("abc", length: 90_000)]);

        var change = ExtrasPlan.Of(day, next, DayScene.NoWork)!;

        Assert.False(next.Lessons[1].IsBonus);
        Assert.Equal(new LessonPlace(day.Lessons[1].Id, next.Lessons[1]), change.Lessons!.Places[1]);
        Assert.Empty(change.Answers);
    }

    [Fact]
    public void A_video_of_ours_put_in_moved_or_taken_out_is_not_for_it()
    {
        var day = DayScene.Delivered([opening, heights]);
        DayChange? With(params PlatformCourseVideo[] videos) => ExtrasPlan.Of(day, DayScene.Content(videos), DayScene.NoWork);

        Assert.NotNull(With(extra, opening, heights));
        Assert.Null(With(extra, opening, heights, DayScene.House("Resgate")));
        Assert.Null(With(extra, heights, opening));
        Assert.Null(With(extra, opening));
        Assert.Null(With(opening, heights));
        Assert.Null(With(extra, extra, opening, heights));
        Assert.Null(With(extra with { Title = " " }, opening, heights));
    }

    [Fact]
    public void Nor_are_other_games()
    {
        var between = new CourseModulePlacement(DayScene.Quiz, 1);
        var day = DayScene.Delivered([opening, heights], between);
        var next = DayScene.Content([extra, opening, heights], between with { AfterVideoCount = 2 });

        Assert.NotNull(ExtrasPlan.Of(day, next, DayScene.NoWork));
        Assert.Null(ExtrasPlan.Of(day, next with { Content = next.Content with { GamificationEnabled = false } }, DayScene.NoWork));
        Assert.Null(ExtrasPlan.Of(day, DayScene.Content([extra, opening, heights]), DayScene.NoWork));
        Assert.Null(ExtrasPlan.Of(day, DayScene.Content([extra, opening with { Checkpoints = [] }, heights], between), DayScene.NoWork));
        Assert.Null(ExtrasPlan.Of(day, DayScene.Content([extra with { Checkpoints = opening.Checkpoints }, opening, heights], between), DayScene.NoWork));
    }

    [Theory]
    [InlineData("checkpoint-9-0")]
    [InlineData("checkpoint-2-0")]
    [InlineData("checkpoint-x-0")]
    public void Nor_is_a_day_with_an_answer_inside_no_video_of_ours(string answered)
    {
        var day = DayScene.Delivered([opening, heights, extra]);
        var next = DayScene.Content([opening, heights]);

        Assert.NotNull(ExtrasPlan.Of(day, next, DayScene.NoWork with { Answered = ["checkpoint-1-0"] }));
        Assert.Null(ExtrasPlan.Of(day, next, DayScene.NoWork with { Answered = [answered] }));
    }

    [Fact]
    public void Nor_is_a_day_that_was_not_kept_whole()
    {
        var day = DayScene.Delivered([opening, heights]);
        var next = DayScene.Content([extra, opening, heights]);
        DayChange? From(PublishedDay kept) => ExtrasPlan.Of(kept, next, DayScene.NoWork);

        Assert.Null(From(day with { Content = null }));
        Assert.Null(From(day with { Content = day.Content! with { Videos = [] } }));
        Assert.Null(From(day with { Lessons = [], Content = day.Content with { Videos = [] } }));
        // one of ours marked as an extra
        Assert.Null(From(day with { Lessons = [day.Lessons[0], day.Lessons[1] with { IsBonus = true }] }));
    }
}
