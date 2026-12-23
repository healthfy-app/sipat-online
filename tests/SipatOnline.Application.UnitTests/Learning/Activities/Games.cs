using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.Activities;

/// <summary>Games made up for the tests.</summary>
internal static class Games
{
    /// <summary>A quiz whose right answer is always the first of its two alternatives.</summary>
    public static GameModule Quiz(int questions, Guid? id = null) => new(id ?? Guid.NewGuid(), "Quiz", GamificationGameType.Quiz,
        [.. Enumerable.Range(1, questions).Select(number => new GameQuestion($"Pergunta {number}", ["Certa", "Errada"], 0))], DateTimeOffset.UnixEpoch);

    /// <summary>A game with no answers to check: three pairs to find.</summary>
    public static GameModule Memory(Guid? id = null) => Board(GamificationGameType.Memory, id);

    /// <summary>A game that asks nothing: three of whatever it is made of, or a picture in two columns.</summary>
    public static GameModule Board(GamificationGameType kind, Guid? id = null) => new(id ?? Guid.NewGuid(), "Tabuleiro", kind, [], DateTimeOffset.UnixEpoch,
        new GameContent(null, ["Um", "Dois", "Três"], [new("A", "a"), new("B", "b"), new("C", "c")],
            [new("Fio", 1, 1, 5, 5), new("Piso", 20, 1, 5, 5), new("Porta", 40, 1, 5, 5)]));

    public static LearningActivity Between(string id, GameModule game) => new(id, game, 1, null, null, null);

    public static LearningActivity InVideo(string id, GameModule game, Guid lesson) => new(id, game, 0, lesson, 5_000, null);
}
