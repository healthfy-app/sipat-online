using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Games;

public sealed record PlaceCourseGamesCommand(Guid CourseId, IReadOnlyList<CourseModulePlacement>? Placements);
