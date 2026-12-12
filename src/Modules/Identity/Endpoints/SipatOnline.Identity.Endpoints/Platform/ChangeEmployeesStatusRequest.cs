namespace SipatOnline.Identity.Endpoints.Platform;

public sealed record ChangeEmployeesStatusRequest(IReadOnlyList<Guid>? UserIds, bool IsActive);
