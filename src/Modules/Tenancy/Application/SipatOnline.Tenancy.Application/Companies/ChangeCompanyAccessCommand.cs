namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The last day the company is open, or null for no term; the reason is optional.</summary>
public sealed record ChangeCompanyAccessCommand(Guid CompanyId, DateOnly? AccessUntil, string? Reason);
