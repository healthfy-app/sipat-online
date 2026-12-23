using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>A game in the middle of a video, as one of the operation's models has it.</summary>
public sealed record ModelCheckpoint(Guid VideoId, Guid ModelId, DateTimeOffset ModelCreatedAt, VideoCheckpoint Checkpoint);
