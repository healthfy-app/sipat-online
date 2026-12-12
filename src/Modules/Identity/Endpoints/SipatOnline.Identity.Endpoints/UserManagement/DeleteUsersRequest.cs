namespace SipatOnline.Identity.Endpoints.UserManagement;

public sealed record DeleteUsersRequest(IReadOnlyList<Guid>? UserIds);
