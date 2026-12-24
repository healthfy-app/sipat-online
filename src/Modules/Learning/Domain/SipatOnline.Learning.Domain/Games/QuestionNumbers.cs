namespace SipatOnline.Learning.Domain.Games;

/// <summary>
/// Which question is which in a game that changes. The first answer of each participant is kept by the number of its question,
/// so a question keeps the one it has when it moves or has its words corrected, and what comes into its place gets another, never
/// used in the game: what was answered to one question is not told of another.
/// </summary>
public static class QuestionNumbers
{
    /// <summary>The first number given: above every place there is. A question that never moved has the number of its place.</summary>
    public const int First = GameLimits.MaximumQuestions;

    /// <summary>A game just made, or copied: each question is known by the place it is in.</summary>
    public static GameModule AsNew(this GameModule game) => game.With([]) with { NextNumber = First };

    /// <summary>
    /// The game as it is kept after a change. A question says the number it had and keeps it while it is still that question; one
    /// that says none has the number of the question it repeats (a page from before the numbers), or is new.
    /// </summary>
    /// <param name="changed">The game as it was written, with the numbers its questions say.</param>
    /// <param name="before">The game as it was kept.</param>
    public static GameModule After(this GameModule changed, GameModule before)
    {
        var known = before.Asks().ToDictionary(question => question.Number);
        var next = before.NextNumber;
        var numbers = new List<int>();
        foreach (var asked in changed.Asks())
        {
            var was = asked.Said is { } said ? known.GetValueOrDefault(said) : known.Values.FirstOrDefault(asked.Repeats);
            // a number is of one question only: the second one to say it is new
            var kept = was is not null && asked.Continues(was) && known.Remove(was.Number);
            numbers.Add(kept ? was!.Number : next++);
        }

        return changed.With([.. numbers.Select((number, place) => number == place ? (int?)null : number)]) with { NextNumber = next };
    }

    /// <summary>The game with every question saying its number, for whoever is going to change it.</summary>
    public static GameModule Numbered(this GameModule game) => game.With([.. game.Asks().Select(question => (int?)question.Number)]);

    /// <summary>The game with these numbers in what it asks, by place; what is left without one, and what it does not ask, says none.</summary>
    private static GameModule With(this GameModule game, IReadOnlyList<int?> numbers)
    {
        var questions = game.GameType.HasQuestions();
        return game with
        {
            Questions = [.. game.Questions.Select((question, place) => question with { Number = questions ? numbers.ElementAtOrDefault(place) : null })],
            Content = game.Content is { Cards: { } cards } content
                ? content with { Cards = [.. cards.Select((card, place) => card with { Number = questions ? null : numbers.ElementAtOrDefault(place) })] }
                : game.Content
        };
    }
}
