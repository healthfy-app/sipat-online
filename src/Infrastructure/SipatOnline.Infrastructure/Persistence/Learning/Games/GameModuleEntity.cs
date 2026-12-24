namespace SipatOnline.Infrastructure.Persistence.Learning.Games;

public sealed class GameModuleEntity
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public int GameType { get; set; }

    public string QuestionsJson { get; set; } = "[]";

    public string? ContentJson { get; set; }

    /// <summary>The number of the next question written in it (see QuestionNumbers): the first answers are kept by the number of their question.</summary>
    public int NextQuestionNumber { get; set; } = 50;

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The company the game belongs to (its own, private to it); null for the operation's, which every company can use.</summary>
    public Guid? TenantId { get; set; }

    /// <summary>The points made in this game count for the company's ranking.</summary>
    public bool CountsForRanking { get; set; }

    /// <summary>The level (see GameDifficulty): easy, medium or hard.</summary>
    public int Difficulty { get; set; } = 1;

    /// <summary>Who made it; null for the ones from before this was kept.</summary>
    public Guid? CreatedBy { get; set; }
}
