using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Board;

/// <summary>The urn as it would be; with <paramref name="DayId"/>, counting the days up to that one only (a draw set ahead on it).</summary>
public sealed record DrawPreviewQuery(Guid SipatEventId, DrawRule Rule, DrawChances Chances, Guid? DayId = null);
