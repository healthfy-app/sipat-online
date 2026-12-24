namespace SipatOnline.Learning.Domain.Distribution;

/// <summary>A game of a day: its id for the participant, which game it is, and where it is (between the videos, or in one of them).</summary>
public sealed record ActivityPlace(string Id, Guid? Game, string? Spot);
