using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

public sealed record PlatformEmployeeSearch(Guid TenantId, PeopleScope Scope, string? Search, bool IncludeInactive, PageRequest Page);
