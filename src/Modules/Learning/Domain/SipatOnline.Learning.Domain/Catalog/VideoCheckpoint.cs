namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>Pauses a video at the given time to show a game module.</summary>
public sealed record VideoCheckpoint(long TimeMilliseconds, Guid ModuleId);
