using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Draws;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Draws;

/// <summary>The platform drawing, at their hour, the draws set ahead.</summary>
public sealed class ScheduledDrawRunnerTests
{
    private static readonly Guid Company = Guid.NewGuid(), Training = Guid.NewGuid(), Today = Guid.NewGuid();
    private static readonly DateTimeOffset AtThree = new(2026, 12, 10, 15, 0, 0, Brasilia.Offset);
    private readonly List<string> journal = [];
    private readonly OneTraining trainings = new(AtThree.AddDays(5));
    private readonly DrawPerson finished = new(Guid.NewGuid(), "Ana", null, null, null);
    private readonly DrawPerson started = new(Guid.NewGuid(), "Beto", null, null, null);

    [Fact]
    public async Task A_draw_whose_hour_came_is_kept_whole_with_its_line_in_one_transaction()
    {
        var store = new FakeScheduledDraws(journal, Waiting(prizes: 2));

        var (drawn, next, failed) = await Runner(store).RunDueAsync(default);

        Assert.Equal((1, null, 0), (drawn, next, failed.Count));
        Assert.Equal(["begin", "hold", "publish", "audit:learning.draw.drawn_on_time", "commit"], journal);
        var draw = Assert.Single(store.Kept.Values);
        Assert.Equal((DrawStatus.Published, (DateTimeOffset?)AtThree), (draw.Status, draw.PublishedAt));
        // only who finished the day is in the urn: the second prize has nobody left
        Assert.Equal(finished.PersonId, Assert.Single(draw.Entries).PersonId);
        Assert.True(draw.KeepsItsUrn());
        Assert.Equal([DrawPickKind.Winner, DrawPickKind.Skipped], draw.Picks.Select(pick => pick.Kind));
        Assert.Equal((finished.PersonId, PrizeDraw.Automatic), (draw.Picks[0].PersonId, draw.Picks[0].By));
    }

    [Fact]
    public async Task One_that_fails_waits_for_the_next_turn_and_holds_back_no_other()
    {
        var (broken, other) = (Waiting(), Waiting());
        var store = new FakeScheduledDraws(journal, broken, other);
        store.Broken.Add(broken.Id);

        var (drawn, _, failed) = await Runner(store).RunDueAsync(default);

        Assert.Equal(1, drawn);
        Assert.Contains(broken.Id.ToString("D"), Assert.Single(failed).Message);
        Assert.Equal((DrawStatus.Scheduled, DrawStatus.Published), (store.Kept[broken.Id].Status, store.Kept[other.Id].Status));
        Assert.Single(journal, "commit");

        store.Broken.Clear();
        Assert.Equal(1, (await Runner(store).RunDueAsync(default)).Drawn);
    }

    [Fact]
    public async Task A_training_that_cannot_be_read_or_is_gone_holds_back_no_other()
    {
        var (broken, gone, other) = (Waiting() with { SipatEventId = Guid.NewGuid() }, Waiting() with { SipatEventId = Guid.NewGuid() }, Waiting());
        trainings.Broken.Add(broken.SipatEventId);
        trainings.Gone.Add(gone.SipatEventId);
        var store = new FakeScheduledDraws(journal, broken, gone, other);

        var (drawn, _, failed) = await Runner(store).RunDueAsync(default);

        Assert.Equal(1, drawn);
        Assert.Contains(broken.SipatEventId.ToString("D"), Assert.Single(failed).Message);
        Assert.Equal((DrawStatus.Scheduled, DrawStatus.Scheduled, DrawStatus.Published),
            (store.Kept[broken.Id].Status, store.Kept[gone.Id].Status, store.Kept[other.Id].Status));
    }

    [Fact]
    public async Task One_taken_out_or_put_on_a_later_hour_at_the_same_moment_is_not_drawn()
    {
        var (gone, later) = (Waiting(), Waiting());
        var store = new FakeScheduledDraws(journal, gone, later);
        store.Meanwhile = () =>
        {
            store.Kept.Remove(gone.Id);
            store.Kept[later.Id] = later with { Time = new TimeOnly(16, 0) };
        };

        var (drawn, _, failed) = await Runner(store).RunDueAsync(default);

        Assert.Equal((0, 0), (drawn, failed.Count));
        Assert.DoesNotContain("commit", journal);
        Assert.Equal(DrawStatus.Scheduled, store.Kept[later.Id].Status);
    }

    [Fact]
    public async Task What_waits_says_when_to_come_back_and_what_is_on_no_day_never_does()
    {
        var store = new FakeScheduledDraws(
            journal, Waiting() with { Time = new TimeOnly(17, 0) }, Waiting() with { Time = new TimeOnly(16, 30) }, Waiting() with { DayId = null });

        var (drawn, next, _) = await Runner(store).RunDueAsync(default);

        Assert.Equal((0, (DateTimeOffset?)AtThree.AddMinutes(90)), (drawn, next));
        Assert.Empty(journal);
    }

    private static PrizeDraw Waiting(int prizes = 1) => new(
        Guid.NewGuid(), Company, Training, DrawMode.Company, DrawRule.Completed, DrawChances.One, prizes, [], DrawStatus.Scheduled, AtThree.AddDays(-1),
        "admin", null, [], [], [], string.Empty, [], "Sorteio do dia", Today, new TimeOnly(15, 0));

    private ScheduledDrawRunner Runner(FakeScheduledDraws store)
    {
        var grids = new FakeGrids([]);
        grids.Kept[trainings.CourseId] = TrainingGrid.Empty.WithDays([new ProgramDay(Today, "Quinta", new DateOnly(2026, 12, 10), null, [], [])]);
        var schedule = new DrawSchedule(trainings, new DayBoard(grids, new ModelCheckpoints(new FakeCheckpoints([]), new FakeGames([]))));
        var reads = new FakeParticipationReads(Row(finished, done: true), Row(started, done: false));
        var urn = new DrawUrn(new FakeReachedTrainings(), reads, new FakeDrawDirectory(finished, started));
        return new ScheduledDrawRunner(store, urn, schedule, new AuditedChange(new FakeUnitOfWork(journal), new FakeAuditTrail(journal)), new FixedClock(AtThree));
    }

    private static LearningParticipantProgress Row(DrawPerson person, bool done) => new(
        person.PersonId, person.Name, person.Name, Guid.NewGuid(), "Quinta", AtThree, 1, done ? 1 : 0, done ? 100 : 0, done, SipatEventId: Training, DayPosition: 1);
}
