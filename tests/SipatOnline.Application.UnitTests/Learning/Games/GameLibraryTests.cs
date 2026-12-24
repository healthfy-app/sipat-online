using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.Games;

/// <summary>The library of games: whose each is, who makes and changes it, and the pictures sent for it.</summary>
public sealed class GameLibraryTests
{
    private readonly Guid company = Guid.NewGuid();
    private readonly CatalogScene scene = new();

    [Fact]
    public async Task The_operation_sees_every_game_and_whose_each_is()
    {
        var (theirs, its) = (scene.Game("Da empresa", company), scene.Game("Da operação"));

        var listed = await new ListGameModules(scene.Access, scene.Games, new FakeCompanyDirectory((company, "Empresa Cedro")))
            .HandleAsync(new ListGameModulesQuery(), default);

        Assert.Equal([(theirs, "Empresa Cedro", 3, true), (its, null, 3, true)],
            listed.Value.Select(item => (item.Module, item.CompanyName, item.UsageCount, item.CanChange)));
    }

    [Fact]
    public async Task A_game_is_the_librarys_or_of_the_company_that_was_let_in()
    {
        var made = await Create(scene).HandleAsync(new CreateGameModuleCommand(CatalogScene.Quiz(" Capacetes ")), default);

        Assert.Equal(("Capacetes", null, scene.Person, false, GameDifficulty.Medium),
            (made.Value.Title, made.Value.TenantId, made.Value.CreatedBy, made.Value.CountsForRanking, made.Value.Difficulty));
        Assert.Equal(["begin", "game:add", "audit:learning.game_module.created", "commit"], scene.Journal);

        var inside = new CatalogScene(company);
        Assert.Equal(CatalogErrors.Forbidden, (await Create(inside).HandleAsync(new CreateGameModuleCommand(CatalogScene.Quiz(), company), default)).Error);
        inside.Grant.Grant(CatalogPermission.MakeGames, company);
        Assert.Equal(CatalogErrors.Forbidden, (await Create(inside).HandleAsync(new CreateGameModuleCommand(CatalogScene.Quiz()), default)).Error);
        Assert.Equal(company, (await Create(inside).HandleAsync(new CreateGameModuleCommand(CatalogScene.Quiz(), company), default)).Value.TenantId);
        Assert.Equal(company, Assert.Single(inside.Audit.Records).TenantId?.Value);
    }

    [Fact]
    public async Task What_is_not_said_of_the_ranking_and_the_level_stays_as_it_was()
    {
        var game = scene.Game(author: Guid.NewGuid());
        scene.Games.Kept[game.Id] = game with { CountsForRanking = true, Difficulty = GameDifficulty.Hard };

        var changed = await Update(scene).HandleAsync(new UpdateGameModuleCommand(game.Id, CatalogScene.Quiz("Botas")), default);

        Assert.Equal(("Botas", true, GameDifficulty.Hard, game.CreatedBy),
            (changed.Value.Title, changed.Value.CountsForRanking, changed.Value.Difficulty, changed.Value.CreatedBy));
        Assert.Equal(["begin", "game:update", "audit:learning.game_module.updated", "commit"], scene.Journal);
        Assert.Equal(GameErrors.TitleInvalid, (await Update(scene).HandleAsync(new UpdateGameModuleCommand(Guid.NewGuid(), CatalogScene.Quiz(" ")), default)).Error);
        Assert.Equal(GameErrors.ModuleNotFound, (await Update(scene).HandleAsync(new UpdateGameModuleCommand(Guid.NewGuid(), CatalogScene.Quiz()), default)).Error);
    }

    [Fact]
    public async Task A_company_changes_and_deletes_only_the_game_it_was_let_in_to()
    {
        var inside = new CatalogScene(company);
        var (its, another) = (inside.Game(company: company), inside.Game(company: company));
        inside.Grant.Grant(CatalogPermission.ChangeGame, its.Id);
        var delete = new DeleteGameModule(inside.Access, inside.Games, inside.Changes);

        Assert.True((await Update(inside).HandleAsync(new UpdateGameModuleCommand(its.Id, CatalogScene.Quiz()), default)).IsSuccess);
        Assert.Equal(CatalogErrors.Forbidden, (await Update(inside).HandleAsync(new UpdateGameModuleCommand(another.Id, CatalogScene.Quiz()), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await delete.HandleAsync(new DeleteGameModuleCommand(another.Id), default)).Error);
        Assert.True((await delete.HandleAsync(new DeleteGameModuleCommand(its.Id), default)).IsSuccess);
        Assert.Equal([another.Id], inside.Games.Kept.Keys);
    }

    [Fact]
    public async Task A_game_that_is_gone_is_not_deleted_twice()
    {
        Assert.Equal(GameErrors.ModuleNotFound,
            (await new DeleteGameModule(scene.Access, scene.Games, scene.Changes).HandleAsync(new DeleteGameModuleCommand(Guid.NewGuid()), default)).Error);
        Assert.Equal(["begin", "game:delete"], scene.Journal);
    }

    [Fact]
    public async Task Many_games_count_for_the_ranking_at_once_and_each_one_that_changed_has_a_line()
    {
        var (one, other) = (scene.Game("Botas"), scene.Game("Capacetes"));
        var mark = new MarkGamesForRanking(scene.Access, scene.Games, scene.Changes);

        Assert.Equal(2, (await mark.HandleAsync(new MarkGamesForRankingCommand([one.Id, other.Id, one.Id], true), default)).Value);
        // the first one counts already
        Assert.Equal(0, (await mark.HandleAsync(new MarkGamesForRankingCommand([one.Id], true), default)).Value);
        Assert.Equal(1, (await mark.HandleAsync(new MarkGamesForRankingCommand([one.Id], false), default)).Value);

        Assert.Equal(
            [
                ("learning.game_module.ranking_on", one.Id), ("learning.game_module.ranking_on", other.Id),
                ("learning.game_module.ranking_off", one.Id)
            ],
            scene.Audit.Records.Select(line => (line.Action, Guid.Parse(line.SubjectId))));
        Assert.Equal(GameErrors.SelectionInvalid, (await mark.HandleAsync(new MarkGamesForRankingCommand([], true), default)).Error);
        Assert.Equal(GameErrors.SelectionInvalid, (await mark.HandleAsync(new MarkGamesForRankingCommand(null, true), default)).Error);
        Assert.Equal(GameErrors.SelectionInvalid,
            (await mark.HandleAsync(new MarkGamesForRankingCommand([.. Enumerable.Range(0, 1001).Select(_ => Guid.NewGuid())], true), default)).Error);
    }

    [Fact]
    public async Task A_picture_is_kept_with_the_type_it_really_has()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 1];
        var add = new AddGameImage(scene.Access, scene.Games, scene.Changes);
        var get = new GetGameImage(scene.Games);

        var kept = await add.HandleAsync(new AddGameImageCommand(jpeg), default);

        Assert.Equal(("image/jpeg", jpeg), (kept.Value.ContentType, (await get.HandleAsync(new GetGameImageQuery(kept.Value.Id), default)).Value.Data));
        Assert.Equal(GameErrors.ImageSizeInvalid, (await add.HandleAsync(new AddGameImageCommand(null), default)).Error);
        Assert.Equal(GameErrors.ImageSizeInvalid, (await add.HandleAsync(new AddGameImageCommand([]), default)).Error);
        Assert.Equal(GameErrors.ImageContentInvalid, (await add.HandleAsync(new AddGameImageCommand([1, 2, 3]), default)).Error);
        Assert.Equal(GameErrors.ImageNotFound, (await get.HandleAsync(new GetGameImageQuery(Guid.NewGuid()), default)).Error);
    }

    private static CreateGameModule Create(CatalogScene scene) => new(scene.Access, scene.Games, scene.Changes);

    private static UpdateGameModule Update(CatalogScene scene) => new(scene.Access, scene.Games, scene.Games, scene.Changes);
}
