using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>A video of a delivered day, with the games in the middle of it.</summary>
public sealed record SnapshotVideo(Guid Id, IReadOnlyList<VideoCheckpoint> Checkpoints);
