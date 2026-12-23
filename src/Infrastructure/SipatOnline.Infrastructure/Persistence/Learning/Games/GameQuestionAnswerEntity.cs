namespace SipatOnline.Infrastructure.Persistence.Learning.Games;

/// <summary>
/// The first answer a participant gave to one question of a game (a question of a quiz, a card of "Seguro ou
/// arriscado?"). Later tries change nothing, so the numbers say how well the question is known, not how well it is
/// remembered from the last try.
/// </summary>
public sealed class GameQuestionAnswerEntity
{
    public Guid TenantId { get; set; }
    public Guid ParticipantId { get; set; }
    public Guid GameModuleId { get; set; }
    public int QuestionIndex { get; set; }
    public bool Correct { get; set; }
    /// <summary>The alternative chosen, by its place in the question; null where the page did not say.</summary>
    public int? Chosen { get; set; }
    public DateTimeOffset AnsweredAt { get; set; }
}
