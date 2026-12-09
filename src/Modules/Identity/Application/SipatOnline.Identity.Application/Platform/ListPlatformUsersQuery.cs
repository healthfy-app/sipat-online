namespace SipatOnline.Identity.Application.Platform;

public sealed record ListPlatformUsersQuery(Guid? TenantId, string? Search, string? Role, int Offset, int Limit);
