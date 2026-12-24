using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Endpoints.Platform;

/// <summary>A page of the people of one company, as the operation's screen reads it: the company and the page side by side.</summary>
public sealed record CompanyEmployeesResponse(
    Guid CompanyId,
    string CompanyKey,
    string CompanyName,
    IReadOnlyList<PlatformCompanyEmployeeSummary> Items,
    int Offset,
    int Limit,
    int TotalCount)
{
    public static CompanyEmployeesResponse Of(PlatformCompanyEmployeePage page) => new(
        page.CompanyId, page.CompanyKey, page.CompanyName, page.People.Items, page.People.Offset, page.People.Limit, page.People.TotalCount);
}
