using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Games;

public sealed record PlaceVideoCheckpointsCommand(Guid CourseId, Guid VideoId, IReadOnlyList<VideoCheckpoint>? Checkpoints);
