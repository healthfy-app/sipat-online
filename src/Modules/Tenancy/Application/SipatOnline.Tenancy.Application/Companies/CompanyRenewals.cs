namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The times a company was opened again, newest first, and the latest changes of its last open day.</summary>
public sealed record CompanyRenewals(IReadOnlyList<CompanyRenewal> Renewals, IReadOnlyList<CompanyAccessChange> Changes);
