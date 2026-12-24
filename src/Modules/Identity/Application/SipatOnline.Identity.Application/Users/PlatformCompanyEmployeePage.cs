using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Users;

/// <summary>A page of the people of one company, with the company they are of.</summary>
public sealed record PlatformCompanyEmployeePage(Guid CompanyId, string CompanyKey, string CompanyName, Page<PlatformCompanyEmployeeSummary> People);
