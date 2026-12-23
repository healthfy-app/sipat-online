using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>How each game went for the people of these units and of this sector (none: of any).</summary>
public sealed record ListGameMetricsQuery(PeopleScope Scope, Guid? SectorId = null);
