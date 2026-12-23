using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Activities;

/// <summary>Games made up for the tests.</summary>
internal static class Games
{
    /// <summary>A quiz whose right answer is always the first of its two alternatives.</summary>
    public static GameModule Quiz(int questions, Guid? id = null) => new(id ?? Guid.NewGuid(), "Quiz", GamificationGameType.Quiz,
        [.. Enumerable.Range(1, questions).Select(number => new GameQuestion($"Pergunta {number}", ["Certa", "Errada"], 0))], DateTimeOffset.UnixEpoch);

    /// <summary>A game with no answers to check.</summary>
    public static GameModule Memory(Guid? id = null) => new(id ?? Guid.NewGuid(), "Memória", GamificationGameType.Memory, [], DateTimeOffset.UnixEpoch);

    public static LearningActivity Between(string id, GameModule game) => new(id, game, 1, null, null, null);

    public static LearningActivity InVideo(string id, GameModule game, Guid lesson) => new(id, game, 0, lesson, 5_000, null);
}
