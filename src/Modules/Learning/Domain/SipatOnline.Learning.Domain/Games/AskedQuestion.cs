namespace SipatOnline.Learning.Domain.Games;

/// <summary>A question as a game asks it: one of a quiz or of a scenario, or a card, which asks whether its situation is safe.</summary>
/// <param name="Place">Where it is in the game now: what the page answers by.</param>
/// <param name="Said">The number the game says it has; none while it is in the place it was made in.</param>
public sealed record AskedQuestion(int Place, int? Said, string Text, IReadOnlyList<string> Options, int CorrectIndex)
{
    /// <summary>Which question it is, wherever it goes in the game: its answers are kept by it.</summary>
    public int Number => Said ?? Place;

    /// <summary>
    /// Whether what was answered to <paramref name="before"/> was answered to this one: the same question and the same
    /// alternatives in the same places, at most with their words corrected (there may be more alternatives after them), and the
    /// same one right.
    /// </summary>
    public bool Continues(AskedQuestion before) =>
        CorrectIndex == before.CorrectIndex && Options.Count >= before.Options.Count && TextCorrection.IsOf(before.Text, Text) &&
        before.Options.Zip(Options).All(option =>
            option.First == option.Second || (!before.Options.Contains(option.Second) && TextCorrection.IsOf(option.First, option.Second)));

    /// <summary>Whether it is that question word for word.</summary>
    public bool Repeats(AskedQuestion other) => CorrectIndex == other.CorrectIndex && Text == other.Text && Options.SequenceEqual(other.Options);
}
