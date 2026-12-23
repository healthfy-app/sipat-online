using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Distribution;

/// <summary>What a day the company already has takes of what its training, or its course, has now.</summary>
public sealed class DayRefreshTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private readonly PlatformCourseVideo opening = DayScene.House("Abertura", DayScene.Quiz);
    private readonly PlatformCourseVideo heights = DayScene.House("Altura");
    private readonly PlatformCourseVideo extra = DayScene.Extra("abc");

    [Fact]
    public async Task A_day_nobody_started_is_written_with_what_there_is_now_even_when_it_is_the_same()
    {
        var days = new FakePublishedDays(Kept(opening));

        Assert.True(await RefreshAsync(days, [opening]));
        Assert.True(await RefreshAsync(days, [heights]));

        Assert.Null(days.Changes[0].Lessons);
        Assert.NotNull(days.Changes[1].Lessons);
        Assert.Null(days.Leaving);
    }

    [Fact]
    public async Task A_day_people_started_stays_when_nothing_changed()
    {
        var days = new FakePublishedDays(Kept(opening)) { Started = true };

        Assert.False(await RefreshAsync(days, [opening]));
        Assert.Empty(days.Changes);
    }

    [Fact]
    public async Task Once_people_started_it_the_change_goes_in_around_what_they_did()
    {
        var day = Kept(opening, heights);
        var days = new FakePublishedDays(day) { Started = true, Work = DayScene.NoWork with { Watched = new HashSet<Guid> { day.Lessons[1].Id } } };

        Assert.True(await RefreshAsync(days, [opening]));

        Assert.Equal([day.Lessons[1].Id], days.Leaving);
        Assert.Equal([day.Lessons[1].Id], Assert.Single(days.Changes).Lessons!.Aside);
    }

    [Fact]
    public async Task In_a_training_that_is_over_such_a_day_takes_no_more_than_extras()
    {
        var days = new FakePublishedDays(Kept(opening)) { Started = true };

        Assert.False(await RefreshAsync(days, [opening, heights], over: true));
        Assert.Empty(days.Changes);
        Assert.True(await RefreshAsync(days, [opening, extra], over: true));
        Assert.Single(days.Changes);
    }

    [Fact]
    public async Task A_course_given_before_brings_only_its_extras()
    {
        var days = new FakePublishedDays(Kept(opening));

        Assert.False(await ExtrasAsync(days, opening));
        Assert.Null(days.Leaving);
        Assert.False(await ExtrasAsync(days, opening, heights));
        Assert.True(await ExtrasAsync(days, opening, extra));
        Assert.Single(days.Changes);
    }

    [Fact]
    public async Task A_day_that_was_never_published_or_has_a_game_that_is_gone_stays_as_it_is()
    {
        var days = new FakePublishedDays(Kept(opening));

        Assert.False(await RefreshAsync(new FakePublishedDays(null), [opening]));
        Assert.False(await RefreshAsync(days, [DayScene.House("Altura", Guid.NewGuid())]));
        Assert.False(await ExtrasAsync(days, DayScene.House("Altura", Guid.NewGuid()), extra));
        Assert.Empty(days.Changes);
    }

    /// <summary>The day delivered with these videos, its games frozen as the library has them.</summary>
    private static PublishedDay Kept(params PlatformCourseVideo[] videos)
    {
        var content = new CourseSnapshots(DayScene.Games()).CreateSnapshotAsync(DayScene.Course(videos), default).Result.Value;
        return DayScene.Delivered(videos) with { Content = content };
    }

    private static DayRefresh On(FakePublishedDays days) => new(days, new CourseSnapshots(DayScene.Games()), new FixedClock(DayScene.Now));

    private static Task<bool> RefreshAsync(FakePublishedDays days, PlatformCourseVideo[] videos, bool over = false) =>
        On(days).RefreshAsync(Company, Guid.NewGuid(), DayScene.Course(videos), over, default);

    private static Task<bool> ExtrasAsync(FakePublishedDays days, params PlatformCourseVideo[] videos) =>
        On(days).BringExtrasAsync(Company, Guid.NewGuid(), DayScene.Course(videos), default);
}
