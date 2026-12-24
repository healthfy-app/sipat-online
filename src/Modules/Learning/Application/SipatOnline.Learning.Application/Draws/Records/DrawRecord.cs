namespace SipatOnline.Learning.Application.Draws.Records;

/// <summary>
/// The record of a draw, to print and keep: the draw, who started it, the whole urn as it was fixed (in the order the
/// tickets are counted) and everything that happened, in order. <see cref="DrawView.UrnIntact"/> says whether the urn
/// still gives the code it gave when the draw started.
/// </summary>
public sealed record DrawRecord(DrawView Draw, string CreatedBy, IReadOnlyList<DrawRecordEntry> Urn, IReadOnlyList<DrawRecordEvent> Events);
