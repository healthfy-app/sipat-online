using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application.CompanyGames;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.CompanyGames;

/// <summary>The games a company has for its trainings, and the ones it makes for itself.</summary>
public sealed class CompanyGameTests
{
    [Fact]
    public async Task It_uses_the_operations_and_its_own_and_a_coordinator_changes_the_ones_they_made()
    {
        var scene = new CompanyGameScene();
        var at = scene.Catalog;
        var (operations, its, mine) = (at.Game("A"), at.Game("B", scene.Company), at.Game("C", scene.Company, at.Person));
        at.Game("D", Guid.NewGuid());
        async Task<IReadOnlyList<(Guid, bool)>> Listed(CompanyReach reach) =>
            [.. (await new ListCompanyGames(new CompanyGameLibrary(at.Access, new FakeProgramPlan(), new FakeCompanyReach(reach), at.Games))
                .HandleAsync(new ListCompanyGamesQuery(), default)).Value.Select(item => (item.Module.Id, item.CanChange))];

        Assert.Equal([(operations.Id, true), (its.Id, true), (mine.Id, true)], await Listed(CompanyReach.Administrator));
        Assert.Equal([(operations.Id, false), (its.Id, false), (mine.Id, true)], await Listed(CompanyGameScene.Coordinator));
    }

    [Fact]
    public async Task On_a_plan_without_games_or_without_a_company_there_are_none()
    {
        var operation = new CatalogScene();
        operation.Game();
        var gold = new CompanyGameScene();
        gold.Catalog.Game();
        var plan = new ProgramPlan(gold.Catalog.Tenant, new FakeCompanyPlans(CompanyPlan.Ouro), new FakePlanSubjects([]), new FakePrivateVideos(default, default));

        Assert.Empty(await new CompanyGameLibrary(operation.Access, new FakeProgramPlan(), new FakeCompanyReach(CompanyReach.Operation), operation.Games).ListAsync(default));
        Assert.Empty(await new CompanyGameLibrary(gold.Catalog.Access, plan, new FakeCompanyReach(CompanyReach.Administrator), gold.Catalog.Games).ListAsync(default));
    }

    [Fact]
    public async Task A_game_it_makes_is_its_own_and_so_is_a_copy_of_the_operations()
    {
        var scene = new CompanyGameScene();
        var at = scene.Catalog;
        var source = at.Game();
        at.Games.Kept[source.Id] = source with { CountsForRanking = true, Difficulty = GameDifficulty.Hard };
        var create = new CreateGameModule(at.Access, at.Games, at.Changes);

        var made = await new CreateCompanyGame(scene.Door, create)
            .HandleAsync(new CreateCompanyGameCommand(CatalogScene.Quiz("Botas"), true, GameDifficulty.Easy), default);
        var copy = await new DuplicateCompanyGame(scene.Door, at.Games, create).HandleAsync(new DuplicateCompanyGameCommand(source.Id), default);

        Assert.Equal(("Botas", scene.Company, at.Person, true, GameDifficulty.Easy),
            (made.Value.Title, made.Value.TenantId, made.Value.CreatedBy, made.Value.CountsForRanking, made.Value.Difficulty));
        Assert.Equal(("Capacetes (cópia)", scene.Company, at.Person, true, GameDifficulty.Hard),
            (copy.Value.Title, copy.Value.TenantId, copy.Value.CreatedBy, copy.Value.CountsForRanking, copy.Value.Difficulty));
        Assert.All(at.Audit.Records, line => Assert.Equal(scene.Company, line.TenantId?.Value));
    }

    [Fact]
    public async Task Another_companys_game_is_not_copied()
    {
        var scene = new CompanyGameScene();
        var at = scene.Catalog;
        var duplicate = new DuplicateCompanyGame(scene.Door, at.Games, new CreateGameModule(at.Access, at.Games, at.Changes));

        Assert.Equal(CompanyGameErrors.NotFound,
            (await duplicate.HandleAsync(new DuplicateCompanyGameCommand(at.Game(company: Guid.NewGuid()).Id), default)).Error);
        Assert.Equal(CompanyGameErrors.NotFound, (await duplicate.HandleAsync(new DuplicateCompanyGameCommand(Guid.NewGuid()), default)).Error);
        Assert.Empty(at.Journal);
    }

    [Fact]
    public async Task It_changes_deletes_and_illustrates_its_own_through_the_door()
    {
        var scene = new CompanyGameScene();
        var at = scene.Catalog;
        var (its, operations) = (at.Game(company: scene.Company), at.Game());
        var update = new UpdateCompanyGame(scene.Door, new UpdateGameModule(at.Access, at.Games, at.Games, at.Changes));
        var delete = new DeleteCompanyGame(scene.Door, new DeleteGameModule(at.Access, at.Games, at.Changes));
        var picture = new AddCompanyGameImage(scene.Door, new AddGameImage(at.Access, at.Games, at.Changes));

        Assert.Equal("Botas", (await update.HandleAsync(new UpdateCompanyGameCommand(its.Id, CatalogScene.Quiz("Botas"), null, null), default)).Value.Title);
        Assert.Equal(CompanyGameErrors.OfTheOperation,
            (await update.HandleAsync(new UpdateCompanyGameCommand(operations.Id, CatalogScene.Quiz("Botas"), null, null), default)).Error);
        Assert.Equal(CompanyGameErrors.OfTheOperation, (await delete.HandleAsync(new DeleteCompanyGameCommand(operations.Id), default)).Error);
        Assert.True((await delete.HandleAsync(new DeleteCompanyGameCommand(its.Id), default)).IsSuccess);
        Assert.Equal([operations.Id], at.Games.Kept.Keys);
        Assert.Equal("image/jpeg", (await picture.HandleAsync(new AddCompanyGameImageCommand([0xFF, 0xD8, 0xFF]), default)).Value.ContentType);
    }
}
