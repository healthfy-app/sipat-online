using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyTrainings;

public sealed record PlaceCompanyTrainingCheckpointsCommand(Guid CourseId, Guid VideoId, IReadOnlyList<VideoCheckpoint>? Checkpoints);
