using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Platform;

public sealed record PlatformEmployeeSearch(Guid TenantId, PeopleScope Scope, string? Search, bool IncludeInactive, int Offset, int Limit);
