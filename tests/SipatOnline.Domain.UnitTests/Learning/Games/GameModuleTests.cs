using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Domain.UnitTests.Learning.Games;

/// <summary>What a game asks whoever plays it: its answers are kept, and its points bounded, by it.</summary>
public sealed class GameModuleTests
{
    private static readonly GameQuestion Helmet = new("Capacete é obrigatório?", ["Sim", "Não"], 0);

    private static readonly GameContent Cards = new(null, null, null, null, Cards: [new("Piso molhado", false), new("Luvas postas", true)]);

    [Theory]
    [InlineData(GamificationGameType.Quiz)]
    [InlineData(GamificationGameType.Scenario)]
    public void A_quiz_and_a_scenario_ask_their_questions(GamificationGameType type) =>
        Assert.Equal([new AskedQuestion(0, null, Helmet.Text, Helmet.Options, Helmet.CorrectIndex)], Game(type).Asks());

    [Fact]
    public void Each_card_asks_whether_its_situation_is_safe()
    {
        var asked = Game(GamificationGameType.SafeOrRisky).Asks();

        Assert.Equal([("Piso molhado", "Arriscado"), ("Luvas postas", "Seguro")], asked.Select(card => (card.Text, card.Options[card.CorrectIndex])));
        Assert.All(asked, card => Assert.Equal(["Arriscado", "Seguro"], card.Options));
        Assert.Empty((Game(GamificationGameType.SafeOrRisky) with { Content = null }).Asks());
    }

    [Theory]
    [InlineData(GamificationGameType.RiskSpotting)]
    [InlineData(GamificationGameType.Puzzle)]
    [InlineData(GamificationGameType.Memory)]
    [InlineData(GamificationGameType.Ordering)]
    public void The_other_kinds_ask_nothing(GamificationGameType type) => Assert.Empty(Game(type).Asks());

    private static GameModule Game(GamificationGameType type) => new(Guid.NewGuid(), "Jogo", type, [Helmet], DateTimeOffset.UnixEpoch, Cards);
}
