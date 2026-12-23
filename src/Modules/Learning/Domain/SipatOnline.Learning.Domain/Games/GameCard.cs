namespace SipatOnline.Learning.Domain.Games;

/// <summary>One card of the "Seguro ou arriscado?" game: a situation, whether it is safe, and why.</summary>
public sealed record GameCard(string Text, bool Safe, string? Explanation = null);
