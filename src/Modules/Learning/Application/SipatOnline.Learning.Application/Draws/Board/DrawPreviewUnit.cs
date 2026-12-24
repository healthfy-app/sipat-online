namespace SipatOnline.Learning.Application.Draws.Board;

/// <summary>A unit before the draw starts: how many people it has in the training, how many the rule puts in the urn, with how many chances. Null id: who has no unit.</summary>
public sealed record DrawPreviewUnit(Guid? UnitId, string Name, int People, int Eligible, int Chances);
