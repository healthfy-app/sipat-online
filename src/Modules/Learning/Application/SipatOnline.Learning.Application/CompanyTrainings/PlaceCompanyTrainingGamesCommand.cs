using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyTrainings;

public sealed record PlaceCompanyTrainingGamesCommand(Guid CourseId, IReadOnlyList<CourseModulePlacement>? Placements);
