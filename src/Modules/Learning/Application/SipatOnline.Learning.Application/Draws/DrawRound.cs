namespace SipatOnline.Learning.Application.Draws;

/// <summary>One prize to draw: its position (1 is the first prize) and the unit whose urn it comes from (null: the whole urn).</summary>
public sealed record DrawRound(int Index, int Prize, Guid? UnitId);
