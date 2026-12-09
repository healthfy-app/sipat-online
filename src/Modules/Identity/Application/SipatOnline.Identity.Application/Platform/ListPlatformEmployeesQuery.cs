using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Platform;

public sealed record ListPlatformEmployeesQuery(Guid TenantId, PeopleScope Scope, string? Search, bool IncludeInactive, int Offset, int Limit);
