namespace SipatOnline.Learning.Application.Draws;

/// <summary>A participant looking at a draw's screen: where they are, and each day they were given with its training and whether it is finished.</summary>
public sealed record DrawViewer(Guid? UnitId, string? UnitName, IReadOnlyList<(Guid SipatEventId, int? DayPosition, bool Done)> Days);
