using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Tests.Learning;

namespace SipatOnline.Application.UnitTests.Learning.Distribution;

/// <summary>The days of a training on their way to the company: all of them or none, and nothing people did in one is lost.</summary>
public sealed class DayDeliveryTests
{
    private static readonly DateOnly Monday = new(2027, 3, 8);
    private static readonly string[] Made = ["begin", "day:add", "audit:learning.course.distributed", "commit"];
    private readonly ProgramTraining training = new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Cancelled: false, Published: true, DayScene.Now.AddDays(-2), DayScene.Now.AddDays(5));
    private readonly PlatformCourseVideo opening = DayScene.House("Abertura");
    private readonly PlatformCourseVideo heights = DayScene.House("Altura");
    private readonly PlatformCourseVideo stretching = DayScene.House("Alongamento");
    private readonly List<string> journal = [];
    private readonly FakeCheckpoints stops = new([]);
    private readonly FakePublishedDays published = new(null);
    private readonly FakeDistributedTracks made;
    private readonly FakeDayTracks tracks;

    public DayDeliveryTests() => (made, tracks) = (new FakeDistributedTracks(journal), new FakeDayTracks(training, journal));

    [Fact]
    public async Task A_day_is_made_the_first_time_then_brought_to_what_there_is_now_or_left_alone_each_in_its_place()
    {
        // the stretching went from Tuesday to a day of its own
        var (first, second, third) = (Day(0, "Segunda", opening), Day(1, "Terça", heights), Day(2, "Quarta", stretching));
        var (same, changed) = (Had(first, opening), Had(second, heights, stretching));
        published.Started = true;

        var delivered = await DeliverAsync(training, first, second, third);

        Assert.Equal(new ProgramApplication(Days: 3, Created: 1, Updated: 1, Kept: 1), delivered.Value);
        Assert.Equal(
            [(same.TrackId, "Segunda", first.Date, 1), (changed.TrackId, "Terça", second.Date, 2), (Assert.Single(made.Made).Track.Id, "Quarta", third.Date, 3)],
            tracks.Placed);
    }

    [Fact]
    public async Task A_day_goes_with_the_games_its_training_has_in_the_middle_of_its_videos()
    {
        var stop = new VideoCheckpoint(10_000, DayScene.Quiz);
        stops.Of(training.CourseId)[opening.Id] = [stop];

        await DeliverAsync(training, Day(0, "Segunda", opening));

        Assert.Equal([stop], Assert.Single(Assert.Single(made.Made).Content.Content.Videos).Checkpoints);
    }

    [Fact]
    public async Task One_day_that_cannot_go_out_leaves_every_other_untouched()
    {
        var delivered = await DeliverAsync(training, Day(0, "Segunda", opening), Day(1, "Terça"));

        Assert.Equal(DistributionErrors.DayEmpty("Terça"), delivered.Error);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task What_somebody_starts_while_the_delivery_waits_for_its_turn_is_not_lost()
    {
        var day = Day(0, "Segunda", opening);
        var watched = Had(day, opening, heights).Lessons[1].Id;
        tracks.WhileWaiting = () => (published.Started, published.Work) = (true, DayScene.NoWork with { Watched = new HashSet<Guid> { watched } });

        await DeliverAsync(training, day);

        Assert.Equal([watched], Assert.Single(published.Changes).Lessons!.Aside);
    }

    [Fact]
    public async Task The_days_open_once_all_are_in_place_and_who_arrived_since_gets_them_once_they_are_written()
    {
        await DeliverAsync(training, Day(0, "Segunda", opening), Day(1, "Terça", heights));

        Assert.Equal(["days:held", .. Made, "days:placed", .. Made, "days:placed", "days:opening", "days:saved", "days:given"], journal);
    }

    [Fact]
    public async Task A_day_refused_as_it_is_made_ends_the_delivery_there()
    {
        var delivered = await DeliverAsync(training, Day(0, "Segunda", opening), Day(1, " ", heights), Day(2, "Quarta", stretching));

        Assert.Equal(LearningTrackErrors.TitleRequired, delivered.Error);
        // whoever asked for it ends the transaction without its commit
        Assert.Equal(["days:held", .. Made, "days:placed"], journal);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public async Task From_the_midnight_in_Brasilia_after_its_last_day_a_day_somebody_started_stays_as_it_was(int ticksLeft, bool over)
    {
        var day = Day(0, "Segunda", opening, heights);
        Had(day, opening);
        published.Started = true;

        var delivered = await DeliverAsync(training with { EndsAt = CompanyAccess.EndedBy(DayScene.Now).AddTicks(ticksLeft) }, day);

        Assert.Equal(new ProgramApplication(1, Created: 0, Updated: over ? 0 : 1, Kept: over ? 1 : 0, over), delivered.Value);
    }

    private static ProgramDay Day(int after, string title, params PlatformCourseVideo[] videos) =>
        new(Guid.NewGuid(), title, Monday.AddDays(after), null, [.. videos.Select(video => video.Id)], []);

    /// <summary>The company has the day already, delivered with these videos.</summary>
    private PublishedDay Had(ProgramDay day, params PlatformCourseVideo[] videos)
    {
        var kept = DayScene.Delivered(videos);
        tracks.Had[day.Id] = kept.TrackId;
        return published.Others[kept.TrackId] = kept;
    }

    private Task<Result<ProgramApplication>> DeliverAsync(ProgramTraining delivered, params ProgramDay[] days)
    {
        var clock = new FixedClock(DayScene.Now);
        var creation = new TrackCreation(made, new FakeDistributionPeople(), new AuditedChange(new FakeUnitOfWork(journal), new FakeAuditTrail(journal)),
            new AuditLines(FakeCurrentActor.Administrator, new FakeTenantContext(training.TenantId), clock), clock);
        var preparation = new DayPreparation(new FakeGrids([]), stops, new FakeVideoLibrary([], opening, heights, stretching), new CourseSnapshots(SceneLibrary.Games()), clock);
        return new DayDelivery(preparation, new DayPublishing(tracks, creation, new DayRefresh(published, clock)), tracks, tracks, clock)
            .DeliverAsync(delivered, days, default);
    }
}
