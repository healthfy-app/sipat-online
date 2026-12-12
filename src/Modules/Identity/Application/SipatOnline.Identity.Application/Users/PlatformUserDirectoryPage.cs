namespace SipatOnline.Identity.Application.Users;

public sealed record PlatformUserDirectoryPage(
    IReadOnlyList<PlatformUserSummary> Items,
    int Offset,
    int Limit,
    int TotalCount);
