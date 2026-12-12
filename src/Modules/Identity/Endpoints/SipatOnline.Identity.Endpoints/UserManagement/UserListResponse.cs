namespace SipatOnline.Identity.Endpoints.UserManagement;

public sealed record UserListResponse(
    int Offset,
    int Limit,
    int TotalCount,
    IReadOnlyList<UserResponse> Items);
