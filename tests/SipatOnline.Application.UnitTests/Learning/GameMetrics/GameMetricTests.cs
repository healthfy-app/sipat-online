using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.GameMetrics;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.GameMetrics;

/// <summary>How each game went, and each of its questions.</summary>
public sealed class GameMetricTests
{
    private static readonly GameQuestion Helmet = new("Capacete é obrigatório?", ["Sim", "Não"], 0);

    [Fact]
    public async Task Each_question_tells_how_many_chose_each_alternative_and_got_it_right()
    {
        var quiz = Game(GamificationGameType.Quiz, "Capacetes", [Helmet, Helmet with { Text = "E a bota?", CorrectIndex = 1 }]);

        var metric = Assert.Single(await ListAsync(new PlayedGame(quiz, 3, 2.466, 80.6, 2, 1, [new(0, 0, true, 2), new(0, 1, false, 4), new(0, null, false, 1), new(1, 1, true, 5)])));

        Assert.Equal(("Capacetes", "Quiz", true, 3, 2.5, 81, 2, 1),
            (metric.Title, metric.GameType, metric.CountsForRanking, metric.Players, metric.AverageStars, metric.AveragePoints, metric.Likes, metric.Dislikes));
        // who did not say which alternative answered all the same
        Assert.Equal((0, 7, 2), (metric.Questions[0].Index, metric.Questions[0].Answered, metric.Questions[0].Correct));
        Assert.Equal([new("Sim", 2, true), new("Não", 4, false)], metric.Questions[0].Options);
        Assert.Equal([new("Sim", 0, false), new("Não", 5, true)], metric.Questions[1].Options);
    }

    [Fact]
    public async Task Each_card_asks_whether_it_is_safe_and_the_games_of_no_question_ask_nothing()
    {
        var cards = Game(GamificationGameType.SafeOrRisky, "Cartões", [], new GameContent(null, null, null, null, Cards: [new("Piso molhado", false), new("Luvas postas", true)]));

        var metrics = await ListAsync(new PlayedGame(cards, 1, 3, 100, 0, 0, [new(1, 1, true, 1)]), new PlayedGame(Game(GamificationGameType.Memory, "Memória", [Helmet]), 1, 3, 100, 0, 0, []));

        Assert.Equal([("Piso molhado", "Arriscado"), ("Luvas postas", "Seguro")],
            metrics[0].Questions.Select(question => (question.Text, question.Options.Single(option => option.Correct).Text)));
        Assert.Equal((1, 1), (metrics[0].Questions[1].Answered, metrics[0].Questions[1].Correct));
        Assert.Empty(metrics[1].Questions);
    }

    [Fact]
    public async Task The_most_played_comes_first_and_then_by_name()
    {
        PlayedGame Played(string title, int players) => new(Game(GamificationGameType.Memory, title, []), players, 3, 100, 0, 0, []);

        Assert.Equal(["Zebra", "abelha", "Botas"], (await ListAsync(Played("Botas", 2), Played("abelha", 2), Played("Zebra", 9))).Select(game => game.Title));
    }

    [Fact]
    public async Task Outside_a_company_there_is_none() =>
        Refused.With(await new ListGameMetrics(new FakeTenantContext(null), new FakeGameMetrics()).HandleAsync(new(PeopleScope.Everyone), default),
            "learning.ranking.company_required", ErrorKind.Forbidden);

    [Fact]
    public async Task The_library_is_told_only_to_the_operation()
    {
        var metrics = new FakeGameMetrics { Library = { new(Guid.NewGuid(), 4, 2.4449, 1, 0) } };

        var library = await new ListLibraryGameMetrics(new CatalogScene().Access, metrics).HandleAsync(new(), default);

        Assert.Equal((4, 2.4), (library.Value[0].Players, library.Value[0].AverageStars));
        Refused.With(await new ListLibraryGameMetrics(new CatalogScene(Guid.NewGuid()).Access, metrics).HandleAsync(new(), default), CatalogErrors.Forbidden.Code, ErrorKind.Forbidden);
    }

    private static GameModule Game(GamificationGameType type, string title, GameQuestion[] questions, GameContent? content = null) =>
        new(Guid.NewGuid(), title, type, questions, DateTimeOffset.UnixEpoch, content, CountsForRanking: true);

    private static async Task<IReadOnlyList<GameMetric>> ListAsync(params PlayedGame[] played)
    {
        var metrics = new FakeGameMetrics();
        metrics.Played.AddRange(played);
        return (await new ListGameMetrics(new FakeTenantContext(Guid.NewGuid()), metrics).HandleAsync(new(PeopleScope.Everyone), default)).Value;
    }
}
