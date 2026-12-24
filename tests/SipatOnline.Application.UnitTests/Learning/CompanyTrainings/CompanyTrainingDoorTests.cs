using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyTrainings;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.CompanyTrainings;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.CompanyTrainings;

/// <summary>Who gets in to a company's training in the video editor, what for, and in which order a refusal is said.</summary>
public sealed class CompanyTrainingDoorTests
{
    private static readonly CatalogPermission[] Permissions =
        [CatalogPermission.TrainingDetails, CatalogPermission.TrainingGrid, CatalogPermission.TrainingActivities];

    [Fact]
    public async Task Without_a_company_there_is_no_door()
    {
        var scene = new CompanyTrainingScene();
        var door = new CompanyTrainingDoor(new FakeTenantContext(null), scene.Catalog.Actor, new FakeCompanyPlans(CompanyPlan.Diamante), scene.Trainings,
            new TrainingWindow(new FakeCompanyAccess(), scene.Catalog.Actor, scene.Catalog.Clock), scene.Catalog.Grant);

        Assert.Equal(LearningErrors.TenantRequired, (await door.EnterAsync(scene.Course.Id, TrainingNeed.View, default)).Error);
    }

    [Theory]
    [InlineData(TrainingNeed.View)]
    [InlineData(TrainingNeed.EditGrid)]
    public async Task A_training_whoever_asks_does_not_see_is_not_there(TrainingNeed need)
    {
        var scene = new CompanyTrainingScene { Plan = CompanyPlan.Bronze };
        scene.Now(training => training with { CompanyId = Guid.NewGuid() });

        Assert.Equal(ProgramErrors.NotFound, (await scene.Door.EnterAsync(scene.Course.Id, need, default)).Error);
    }

    [Theory]
    [InlineData(TrainingNeed.EditDetails, CatalogPermission.TrainingDetails)]
    [InlineData(TrainingNeed.EditGrid, CatalogPermission.TrainingGrid)]
    [InlineData(TrainingNeed.EditActivities, CatalogPermission.TrainingActivities)]
    public async Task Getting_in_opens_that_one_thing_on_that_training_alone(TrainingNeed need, CatalogPermission opened)
    {
        var scene = new CompanyTrainingScene();

        var open = await scene.Door.EnterAsync(scene.Course.Id, need, default);

        Assert.Equal(scene.Training, open.Value.Training);
        Assert.Equal([opened], Permissions.Where(permission => scene.Catalog.Grant.Covers(permission, scene.Course.Id)));
        Assert.DoesNotContain(Permissions, permission => scene.Catalog.Grant.Covers(permission, scene.Training.Id));
    }

    [Fact]
    public async Task To_see_it_opens_nothing_whatever_the_plan_the_term_or_whose_it_is()
    {
        var scene = new CompanyTrainingScene { Plan = CompanyPlan.Bronze, Term = new CompanyAccess(new DateOnly(2026, 12, 1)) };
        scene.Now(training => training with { Own = false, EndsAt = scene.Catalog.Clock.GetUtcNow().AddDays(-30) });

        var open = await scene.Door.EnterAsync(scene.Course.Id, TrainingNeed.View, default);

        Assert.Equal(new TrainingAccess(false, false, false, false, CompanyPlan.Bronze, false), open.Value.Access);
        Assert.DoesNotContain(Permissions, permission => scene.Catalog.Grant.Covers(permission, scene.Course.Id));
    }

    [Fact]
    public async Task Whose_it_is_comes_before_the_plan_and_the_plan_before_the_term()
    {
        var past = new CompanyAccess(new DateOnly(2026, 12, 20));
        var (bronze, diamond) = (new CompanyTrainingScene { Plan = CompanyPlan.Bronze, Term = past }, new CompanyTrainingScene { Term = past });
        CompanyTraining Ended(CompanyTraining training) => training with { EndsAt = bronze.Catalog.Clock.GetUtcNow().AddDays(-10) };
        bronze.Now(training => Ended(training) with { Own = false });
        async Task<DomainError> Refused(CompanyTrainingScene scene, TrainingNeed need) => (await scene.Door.EnterAsync(scene.Course.Id, need, default)).Error;

        Assert.Equal(CompanyTrainingErrors.NotTheirs, await Refused(bronze, TrainingNeed.EditGrid));
        bronze.Now(Ended);
        Assert.Equal(PlanRefusal.Of(PlanFeature.Grid), await Refused(bronze, TrainingNeed.EditDetails));
        Assert.Equal(PlanRefusal.Of(PlanFeature.Grid), await Refused(bronze, TrainingNeed.EditGrid));
        Assert.Equal(PlanRefusal.Of(PlanFeature.Games), await Refused(bronze, TrainingNeed.EditActivities));
        diamond.Now(Ended);
        Assert.Equal(TrainingWindowErrors.Ended, await Refused(diamond, TrainingNeed.EditActivities));
        Assert.DoesNotContain(Permissions, permission => diamond.Catalog.Grant.Covers(permission, diamond.Course.Id));
    }

    [Theory]
    [InlineData(CompanyPlan.Bronze, false, false, false)]
    [InlineData(CompanyPlan.Prata, true, false, false)]
    [InlineData(CompanyPlan.Ouro, true, false, false)]
    [InlineData(CompanyPlan.Diamante, true, true, true)]
    public void What_a_company_may_do_in_it_follows_the_plan(CompanyPlan plan, bool builds, bool activities, bool sends)
    {
        Assert.Equal(new TrainingAccess(builds, builds, activities, sends, plan, true), TrainingAccess.Of(plan, operation: false, own: true));
        Assert.Equal(new TrainingAccess(false, false, false, false, plan, false), TrainingAccess.Of(plan, operation: false, own: false));
    }

    [Fact]
    public async Task On_bronze_the_operation_builds_the_training_and_the_games_still_follow_the_plan()
    {
        var scene = new CompanyTrainingScene { Plan = CompanyPlan.Bronze, Asking = FakeCurrentActor.Operator, Term = new CompanyAccess(new DateOnly(2026, 12, 20)) };
        scene.Now(training => training with { EndsAt = scene.Catalog.Clock.GetUtcNow().AddDays(-10) });

        Assert.True((await scene.Door.EnterAsync(scene.Course.Id, TrainingNeed.EditGrid, default)).IsSuccess);
        Assert.Equal(PlanRefusal.Of(PlanFeature.Games), (await scene.Door.EnterAsync(scene.Course.Id, TrainingNeed.EditActivities, default)).Error);
    }
}
