namespace SipatOnline.Learning.Application.Distribution;

/// <summary>
/// Where a game of a delivered day opens: after this many of the day's videos (0: before the first). Its own type, not the
/// training's: what is frozen is compared word for word with what would be frozen now, so a field more there would make
/// every day already delivered look changed.
/// </summary>
public sealed record SnapshotGame(Guid ModuleId, int AfterVideoCount);
