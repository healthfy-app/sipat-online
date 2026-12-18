namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The times a company was opened again, and the latest changes of its last open day.</summary>
public sealed record ListCompanyRenewalsQuery(Guid CompanyId);
