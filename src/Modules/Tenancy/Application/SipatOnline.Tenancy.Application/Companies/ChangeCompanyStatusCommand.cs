namespace SipatOnline.Tenancy.Application.Companies;

public sealed record ChangeCompanyStatusCommand(Guid CompanyId, bool IsActive);
