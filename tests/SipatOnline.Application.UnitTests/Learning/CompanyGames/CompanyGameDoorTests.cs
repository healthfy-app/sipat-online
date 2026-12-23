using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyGames;

namespace SipatOnline.Application.UnitTests.Learning.CompanyGames;

/// <summary>Who makes and changes a company's own games, and what getting in opens.</summary>
public sealed class CompanyGameDoorTests
{
    [Fact]
    public async Task Without_a_company_or_the_plan_nobody_makes_games()
    {
        var operation = new Catalog.CatalogScene();
        var none = new CompanyGameDoor(operation.Access, new FakeCompanyPlans(CompanyPlan.Diamante), new FakeCompanyReach(CompanyReach.Operation),
            operation.Games, new FakeCompanyTrainings(), operation.Grant);
        var gold = new CompanyGameScene { Plan = CompanyPlan.Ouro };

        Assert.Equal(LearningErrors.CompanyRequired, (await none.EnterToMakeAsync(default)).Error);
        Assert.Equal(PlanRefusal.Of(PlanFeature.Games), (await gold.Door.EnterToMakeAsync(default)).Error);
        // the plan is said before the game is looked for
        Assert.Equal(PlanRefusal.Of(PlanFeature.Games), (await gold.Door.EnterToChangeAsync(Guid.NewGuid(), default)).Error);
        Assert.False(gold.Catalog.Grant.Covers(CatalogPermission.MakeGames, gold.Company));
    }

    [Fact]
    public async Task To_make_games_opens_the_companys_and_changes_none()
    {
        var scene = new CompanyGameScene();
        var game = scene.Catalog.Game(company: scene.Company);

        Assert.Equal(scene.Company, (await scene.Door.EnterToMakeAsync(default)).Value);

        Assert.True(scene.Catalog.Grant.Covers(CatalogPermission.MakeGames, scene.Company));
        Assert.False(scene.Catalog.Grant.Covers(CatalogPermission.ChangeGame, game.Id));
    }

    [Fact]
    public async Task To_change_a_game_opens_that_one_alone()
    {
        var scene = new CompanyGameScene();
        var (its, another) = (scene.Catalog.Game(company: scene.Company), scene.Catalog.Game(company: scene.Company));

        Assert.Equal(its, (await scene.Door.EnterToChangeAsync(its.Id, default)).Value);

        Assert.True(scene.Catalog.Grant.Covers(CatalogPermission.ChangeGame, its.Id));
        Assert.False(scene.Catalog.Grant.Covers(CatalogPermission.ChangeGame, another.Id));
        Assert.False(scene.Catalog.Grant.Covers(CatalogPermission.MakeGames, scene.Company));
    }

    [Fact]
    public async Task Another_companys_game_is_not_there_and_the_operations_is_only_copied()
    {
        var scene = new CompanyGameScene();
        var (theirs, operations) = (scene.Catalog.Game(company: Guid.NewGuid()), scene.Catalog.Game());

        Assert.Equal(CompanyGameErrors.NotFound, (await scene.Door.EnterToChangeAsync(theirs.Id, default)).Error);
        Assert.Equal(CompanyGameErrors.NotFound, (await scene.Door.EnterToChangeAsync(Guid.NewGuid(), default)).Error);
        Assert.Equal(CompanyGameErrors.OfTheOperation, (await scene.Door.EnterToChangeAsync(operations.Id, default)).Error);
        Assert.False(scene.Catalog.Grant.Covers(CatalogPermission.ChangeGame, operations.Id));
    }

    [Fact]
    public async Task A_coordinator_changes_the_ones_they_made_while_no_training_of_others_has_them()
    {
        var scene = new CompanyGameScene { Reach = CompanyGameScene.Coordinator };
        var its = scene.Catalog.Game(company: scene.Company, author: scene.Catalog.Person);
        var (anothers, nobodys) = (scene.Catalog.Game(company: scene.Company, author: Guid.NewGuid()), scene.Catalog.Game(company: scene.Company));

        Assert.True((await scene.Door.EnterToChangeAsync(its.Id, default)).IsSuccess);
        Assert.Equal(CompanyGameErrors.OfTheCompany, (await scene.Door.EnterToChangeAsync(anothers.Id, default)).Error);
        Assert.Equal(CompanyGameErrors.OfTheCompany, (await scene.Door.EnterToChangeAsync(nobodys.Id, default)).Error);

        var shared = scene.Catalog.Game(company: scene.Company, author: scene.Catalog.Person);
        scene.Trainings.InOthers.Add(shared.Id);
        Assert.Equal(CompanyGameErrors.InOthersTraining, (await scene.Door.EnterToChangeAsync(shared.Id, default)).Error);
        Assert.False(scene.Catalog.Grant.Covers(CatalogPermission.ChangeGame, shared.Id));
    }

    [Fact]
    public async Task An_administrator_changes_any_of_the_company_wherever_it_is()
    {
        var scene = new CompanyGameScene();
        var game = scene.Catalog.Game(company: scene.Company, author: Guid.NewGuid());
        scene.Trainings.InOthers.Add(game.Id);

        Assert.True((await scene.Door.EnterToChangeAsync(game.Id, default)).IsSuccess);
    }
}
