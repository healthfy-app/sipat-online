using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Domain.Games;

/// <summary>A game of the library: the operation's, or one a company made for itself.</summary>
public sealed record GameModule(
    Guid Id,
    string Title,
    GamificationGameType GameType,
    IReadOnlyList<GameQuestion> Questions,
    DateTimeOffset CreatedAt,
    GameContent? Content = null,
    Guid? TenantId = null,
    // the points made in this game count for the company's ranking
    bool CountsForRanking = false,
    // a game made before the levels existed is a medium one, which plays as it always did
    GameDifficulty Difficulty = GameDifficulty.Medium,
    // who made it; a coordinator changes only the company's games they made
    Guid? CreatedBy = null,
    // the number of the next question written in it (see QuestionNumbers): the days that have the game do not keep it
    [property: JsonIgnore] int NextNumber = QuestionNumbers.First)
{
    /// <summary>Whether a company may use it: the operation's games are for all, and a company's only for itself.</summary>
    public bool IsFor(Guid company) => TenantId is null || TenantId == company;

    /// <summary>Whether this person made it. Nobody made one whose author is not known.</summary>
    public bool IsBy(Guid? person) => person is not null && CreatedBy == person;

    /// <summary>Whether it can be played: it has what its kind is made of.</summary>
    public bool IsReady => GameType.HasQuestions() ? Questions.Count > 0 : Content is not null;

    /// <summary>
    /// What it asks whoever plays it, in order, with the right answer of each: the questions of a quiz or of a scenario and,
    /// for each situation of "Seguro ou arriscado?" and of "Corta o risco", whether it is safe. The other kinds ask nothing.
    /// </summary>
    public IReadOnlyList<AskedQuestion> Asks() => GameType switch
    {
        _ when GameType.HasQuestions() =>
            [.. Questions.Select((question, place) => new AskedQuestion(place, question.Number, question.Text, question.Options, question.CorrectIndex))],
        _ when GameType.HasSituations() =>
            [.. (Content?.Cards ?? []).Select((card, place) => new AskedQuestion(place, card.Number, card.Text, ["Arriscado", "Seguro"], card.Safe ? 1 : 0))],
        _ => []
    };
}
