using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Platform;

public sealed record PlatformEmployeeSearch(Guid TenantId, PeopleScope Scope, string? Search, bool IncludeInactive, PageRequest Page, PlatformEmployeeOrder Order);
