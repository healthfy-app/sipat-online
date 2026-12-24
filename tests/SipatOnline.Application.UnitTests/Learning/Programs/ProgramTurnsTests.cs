using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Programs;

/// <summary>Two people at the same training: who waited for the other goes on from what they left, never from what was read before.</summary>
public sealed class ProgramTurnsTests
{
    private static readonly DateOnly Monday = new(2027, 4, 5);

    private readonly CatalogScene scene = new(Guid.NewGuid());
    private readonly FakeProgramContents contents = new();
    private readonly JournaledTrainings trainings;
    private readonly FakeProgramDelivery delivery;
    private readonly ProgramTraining training;
    private readonly ProgramDay day;

    public ProgramTurnsTests()
    {
        training = new ProgramTraining(
            Guid.NewGuid(), scene.Tenant.CurrentTenantId!.Value.Value, Guid.NewGuid(), false, false, EndOf(Monday.AddDays(-1)), EndOf(Monday));
        trainings = new JournaledTrainings(scene.Journal) { Training = training };
        delivery = new FakeProgramDelivery(scene.Journal);
        day = new ProgramDay(Guid.NewGuid(), "Segunda", Monday, null, [scene.Video().Id], []);
        Keep(day);
    }

    [Fact]
    public async Task What_goes_out_is_what_the_person_saving_the_days_left()
    {
        var added = scene.Video("Altura").Id;
        trainings.WhileWaiting = () => Keep(day with { VideoIds = [.. day.VideoIds, added] });

        var launched = await Launching.LaunchAsync(training.Id, default);

        Assert.True(launched.IsSuccess);
        Assert.Equal([.. day.VideoIds, added], Assert.Single(delivery.Days!).VideoIds);
    }

    [Fact]
    public async Task One_published_meanwhile_is_not_published_twice()
    {
        trainings.WhileWaiting = () => trainings.Training = training with { Published = true };

        await Launching.LaunchAsync(training.Id, default);

        Assert.Equal(["begin", "hold", "deliver", "audit:learning.sipat.launched", "commit"], scene.Journal);
    }

    [Fact]
    public async Task One_ended_meanwhile_delivers_nothing()
    {
        trainings.WhileWaiting = () => trainings.Training = training with { Cancelled = true };

        Assert.Equal(ProgramErrors.Cancelled, (await Launching.LaunchAsync(training.Id, default)).Error);

        Assert.Null(delivery.Days);
        Assert.DoesNotContain("commit", scene.Journal);
    }

    [Fact]
    public async Task One_somebody_started_meanwhile_is_not_deleted()
    {
        trainings.Training = training with { Published = true };
        trainings.WhileWaiting = () => trainings.Use = new ProgramUse(Delivered: true, Started: true);

        Assert.Equal(ProgramErrors.Started, (await Deleting.DeleteAsync(training.Id, justCreated: false, default)).Error);

        Assert.Equal(["begin", "hold", "hold:days"], scene.Journal);
    }

    [Fact]
    public async Task One_that_was_ended_leaves_with_what_people_did_and_nobody_does_more_meanwhile()
    {
        (trainings.Training, trainings.Use) = (training with { Cancelled = true }, new ProgramUse(Delivered: true, Started: true));

        Assert.True((await Deleting.DeleteAsync(training.Id, justCreated: false, default)).IsSuccess);

        Assert.Equal(["begin", "hold", "hold:days", "delete", "audit:sipat.deleted", "commit"], scene.Journal);
    }

    [Fact]
    public async Task A_limit_changed_meanwhile_is_not_put_back_by_a_save_that_does_not_speak_of_it()
    {
        contents.Schedule = new TrainingSchedule(Monday.AddDays(4), false);
        var changed = new TrainingSchedule(Monday.AddDays(11), true);
        trainings.WhileWaiting = () => contents.Schedule = changed;

        var saved = await Saving.SaveAsync(training.Id, [day], endsOn: null, keepLimit: true, opensByDay: null, default);

        Assert.True(saved.IsSuccess);
        Assert.Equal(changed, contents.Schedule);
        Assert.Equal(EndOf(Monday.AddDays(11)), trainings.Training!.EndsAt);
    }

    [Fact]
    public async Task Each_save_says_what_it_left_and_one_that_changes_nothing_says_nothing()
    {
        var longer = day with { VideoIds = [.. day.VideoIds, scene.Video("Altura").Id] };

        await SaveAsync(day);
        await SaveAsync(longer);
        await SaveAsync(longer);
        await SaveAsync(longer, Monday.AddDays(4));

        Assert.Equal(
            [("sipat.plan.saved", "1 dia, 2 vídeos, 0 jogos"), ("sipat.plan.saved", "1 dia, 2 vídeos, 0 jogos")],
            scene.Audit.Records.Select(line => (line.Action, line.Detail)));

        async Task SaveAsync(ProgramDay asked, DateOnly? endsOn = null) =>
            Assert.True((await Saving.SaveAsync(training.Id, [asked], endsOn, keepLimit: false, opensByDay: null, default)).IsSuccess);
    }

    [Fact]
    public async Task A_limit_before_the_last_day_leaves_the_training_as_it_was()
    {
        var added = day with { VideoIds = [scene.Video("Altura").Id] };

        var saved = await Saving.SaveAsync(training.Id, [added], Monday.AddDays(-1), keepLimit: false, opensByDay: null, default);

        Assert.Equal(ProgramErrors.LimitBeforeLastDay, saved.Error);
        Assert.Equal(["begin", "hold"], scene.Journal);
        Assert.Equal(day.VideoIds, Assert.Single(scene.Grids.Kept[training.CourseId].Days()).VideoIds);
    }

    private static DateTimeOffset EndOf(DateOnly date) => new(date.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    private void Keep(ProgramDay kept) =>
        scene.Grids.Kept[training.CourseId] = scene.Grids.Kept.GetValueOrDefault(training.CourseId, TrainingGrid.Empty).WithDays([kept]);

    private ProgramAccess Access => new(scene.Tenant, trainings, new TrainingWindow(new FakeCompanyAccess(), scene.Actor, scene.Clock));

    private DayBoard Board => new(scene.Grids, new ModelCheckpoints(scene.Stops));

    private ProgramRules Rules
    {
        get
        {
            var plan = new FakeProgramPlan();
            return new ProgramRules(plan, scene.DayRules, scene.Library, new BlockedVideos(plan, new FakeProgramQueries(), scene.Tenant));
        }
    }

    private ProgramChange Change => new(scene.Changes, scene.Lines, trainings);

    private ProgramDeleting Deleting => new(Access, trainings, [], Change, scene.Clock);

    private ProgramSaving Saving => new(Access, Rules, trainings, contents, Board, Change);

    private ProgramLaunching Launching => new(Access, Board, Rules, contents, new ProgramRelease(trainings, Change, delivery));
}
