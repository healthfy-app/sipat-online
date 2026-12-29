using SipatOnline.Learning.Domain.Activities;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Tests;

namespace SipatOnline.Domain.UnitTests.Learning.Activities;

/// <summary>
/// A perfect game of each kind and level, as the page counts its points (games/gameKit.ts): the ceiling of the server never
/// takes points from who made them.
/// </summary>
public sealed class GamePointsSharedCasesTests
{
    private static readonly IReadOnlyDictionary<string, Case> Cases = SharedCases.Read<Case>("game-points.json", item => item.Name);

    public static TheoryData<string> Names => [.. Cases.Keys];

    [Theory, MemberData(nameof(Names))]
    public void A_perfect_game_fits_under_the_ceiling_of_the_server(string name)
    {
        var played = Cases[name];
        var game = played.Game();
        var allRight = game.Asks().Select((question, index) => new GameAnswer(index, true, question.CorrectIndex)).ToList();

        Assert.Equal(played.PerfectScore, GameScoreCeiling.Of(game, allRight));
    }

    /// <param name="Count">Questions, cards, pairs, risks or steps; of a puzzle, the columns before the level changes them.</param>
    private sealed record Case(string Name, GamificationGameType GameType, GameDifficulty Difficulty, int Count, int PerfectScore)
    {
        public GameModule Game() => new(
            Guid.NewGuid(), Name, GameType, Each(_ => new GameQuestion("Certo?", ["Sim", "Não"], 0)), DateTimeOffset.UnixEpoch, Content(), Difficulty: Difficulty);

        private GameContent Content() => new(
            null, Each(index => $"Passo {index}"), Each(index => new GamePair($"A{index}", $"B{index}")),
            Each(index => new GameRisk($"Risco {index}", 0, 0, 10, 10)), Count, Each(index => new GameCard($"Situação {index}", index % 2 == 0)),
            [new("Uma parte", Each(index => $"Carta {index}").Take(1).ToArray()), new("As outras", Each(index => $"Carta {index}").Skip(1).ToArray())]);

        private IReadOnlyList<T> Each<T>(Func<int, T> make) => [.. Enumerable.Range(0, Count).Select(make)];
    }
}
