namespace SipatOnline.Learning.Domain.Games;

/// <summary>One group of the "Separa certo" game, and the cards that belong to it.</summary>
public sealed record GameGroup(string Label, IReadOnlyList<string> Items);
