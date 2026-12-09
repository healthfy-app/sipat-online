namespace SipatOnline.Identity.Application.Platform;

public sealed record ChangePlatformEmployeesCommand(Guid TenantId, IReadOnlyList<Guid>? UserIds, bool IsActive);
