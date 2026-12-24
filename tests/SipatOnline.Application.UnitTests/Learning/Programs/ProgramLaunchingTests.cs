using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Programs;

/// <summary>What of a training may go live: within the company's time, and what its plan has today.</summary>
public sealed class ProgramLaunchingTests
{
    private readonly CatalogScene scene = new(Guid.NewGuid());
    private readonly JournaledTrainings trainings;
    private readonly DateOnly lastDay;

    public ProgramLaunchingTests()
    {
        lastDay = DateOnly.FromDateTime(scene.Clock.GetUtcNow().UtcDateTime).AddDays(30);
        trainings = new JournaledTrainings(scene.Journal)
        {
            // it ends as its last day does
            Training = new ProgramTraining(Guid.NewGuid(), scene.Tenant.CurrentTenantId!.Value.Value, Guid.NewGuid(), Cancelled: false, Published: false,
                scene.Clock.GetUtcNow(), new DateTimeOffset(lastDay.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)),
        };
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(null, true)]
    public async Task One_that_ends_after_the_company_does_stays_as_it_was(int? companyEndsAfter, bool goesOut)
    {
        KeepDays(new ProgramDay(Guid.NewGuid(), "Segunda", lastDay, null, [scene.Video().Id], []));
        var days = Days(term: companyEndsAfter is { } apart ? new CompanyAccess(lastDay.AddDays(apart)) : null);

        var launched = await days.Launching.LaunchAsync(trainings.Training!.Id, default);

        Assert.Equal(goesOut ? null : "sipat.training_after_access", launched.IsSuccess ? null : launched.Error.Code);
        Assert.Equal(goesOut, days.Delivery.Days is not null);
        Assert.Equal(goesOut ? ["sipat.published", "learning.sipat.launched"] : [], scene.Audit.Records.Select(line => line.Action));
        Assert.Equal(goesOut, scene.Journal.Contains("commit"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_games_go_out_only_where_the_plan_has_them_today(bool hasGames)
    {
        var quiz = scene.Game().Id;
        KeepDays(new ProgramDay(Guid.NewGuid(), "Segunda", lastDay, null, [scene.Video().Id], [quiz], [new ProgramGamePlace(quiz, 0)]));
        var days = Days(hasGames: hasGames);

        await days.Launching.LaunchAsync(trainings.Training!.Id, default);

        Assert.Equal(hasGames ? [quiz] : [], Assert.Single(days.Delivery.Days!).GameIds);
        // left out, they stay with the training, for when the plan has them
        Assert.Equal([quiz], Assert.Single(scene.Grids.Kept[trainings.Training.CourseId].Days()).GameIds);
    }

    private void KeepDays(params ProgramDay[] days) => scene.Grids.Kept[trainings.Training!.CourseId] = TrainingGrid.Empty.WithDays(days);

    private ProgramScene Days(CompanyAccess? term = null, bool hasGames = true) =>
        new(scene, trainings, new FakeProgramContents()) { Term = term, HasGames = hasGames };
}
