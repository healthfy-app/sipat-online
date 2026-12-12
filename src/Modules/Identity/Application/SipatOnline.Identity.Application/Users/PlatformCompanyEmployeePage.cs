namespace SipatOnline.Identity.Application.Users;

public sealed record PlatformCompanyEmployeePage(
    Guid CompanyId,
    string CompanyKey,
    string CompanyName,
    IReadOnlyList<PlatformCompanyEmployeeSummary> Items,
    int Offset,
    int Limit,
    int TotalCount);
