using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Programs.Ready;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Programs;

/// <summary>A training taken ready from the operation: its days, its cover and its publication, together or not at all.</summary>
public sealed class TakeReadyTrainingTests
{
    private static readonly DateOnly Monday = new(2027, 4, 5);

    private readonly CatalogScene scene = new(Guid.NewGuid());
    private readonly FakeProgramContents contents;
    private readonly JournaledTrainings trainings;
    private readonly ProgramTraining taken;
    private ReadyTraining ready;
    private readonly Guid quiz;

    public TakeReadyTrainingTests()
    {
        taken = new ProgramTraining(Guid.NewGuid(), scene.Tenant.CurrentTenantId!.Value.Value, Guid.NewGuid(), Cancelled: false, Published: false,
            new DateTimeOffset(Monday.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero), new DateTimeOffset(Monday.AddDays(4).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
        trainings = new JournaledTrainings(scene.Journal) { Training = taken };
        contents = new FakeProgramContents(scene.Journal);
        quiz = scene.Game().Id;
        var day = new ProgramDay(Guid.NewGuid(), "Segunda", Monday, "Quedas", [scene.Video("Altura").Id], [quiz], [new ProgramGamePlace(quiz, 0)]);
        ready = new ReadyTraining(Guid.NewGuid(), "SIPAT pronta", CoverVersion: 1, [day], Videos: 1, DurationMilliseconds: 60_000, OpensByDay: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task It_goes_live_with_what_the_plan_has_and_the_rest_waits_with_it(bool hasGames)
    {
        var (days, answer) = await TakeAsync(hasGames);

        Assert.True(answer.IsSuccess);
        Assert.Equal(hasGames ? [quiz] : [], Assert.Single(days.Delivery.Days!).GameIds);
        Assert.Equal([quiz], Assert.Single(scene.Grids.Kept[taken.CourseId].Days()).GameIds);
        Assert.Equal([(ready.CourseId, taken.CourseId)], contents.Covers);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_game_that_another_company_made_for_itself_stays_behind(bool hasGames)
    {
        var foreign = scene.Game("Jogo da Triwatt", company: Guid.NewGuid()).Id;
        var day = ready.Days[0];
        ready = ready with { Days = [day with { GameIds = [foreign, quiz], GamePlaces = [new ProgramGamePlace(foreign, 0), new ProgramGamePlace(quiz, 1)] }] };

        await TakeAsync(hasGames);

        var kept = Assert.Single(scene.Grids.Kept[taken.CourseId].Days());
        Assert.Equal([quiz], kept.GameIds);
        Assert.Equal([new ProgramGamePlace(quiz, 1)], kept.GamePlaces);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(false, false)]
    public async Task How_its_days_open_is_theirs_to_say_and_the_operation_s_when_they_do_not(bool? said, bool opensByDay)
    {
        await TakeAsync(opensByDay: said);

        Assert.Equal(new TrainingSchedule(Monday.AddDays(4), opensByDay), contents.Schedule);
    }

    [Fact]
    public async Task One_that_cannot_go_live_is_not_taken()
    {
        trainings.Refused = ProgramErrors.Cancelled;

        var (days, answer) = await TakeAsync();

        Assert.Equal(ProgramErrors.Cancelled, answer.Error);
        Assert.Null(days.Delivery.Days);
        // the days and the cover had joined the transaction, which ends without its commit
        Assert.NotEqual("commit", scene.Journal[^1]);
    }

    private async Task<(ProgramScene Days, Result<ProgramApplication> Answer)> TakeAsync(bool hasGames = true, bool? opensByDay = null)
    {
        var days = new ProgramScene(scene, trainings, contents) { HasGames = hasGames };
        var useCase = new TakeReadyTraining(days.Saving, trainings, contents, days.Launching, scene.UnitOfWork);
        return (days, await useCase.HandleAsync(new TakeReadyTrainingCommand(taken.Id, ready, Monday.AddDays(4), opensByDay), default));
    }
}
