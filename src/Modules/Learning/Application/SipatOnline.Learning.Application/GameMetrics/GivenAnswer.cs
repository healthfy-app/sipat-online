namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>An alternative of a question of a game, and how many people chose it at their first try.</summary>
/// <param name="Chosen">The alternative, by its place in the question; none where the page did not say which.</param>
public sealed record GivenAnswer(int Question, int? Chosen, bool Correct, int Times);
