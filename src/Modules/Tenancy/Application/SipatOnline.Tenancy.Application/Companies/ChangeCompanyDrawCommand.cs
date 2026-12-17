namespace SipatOnline.Tenancy.Application.Companies;

public sealed record ChangeCompanyDrawCommand(Guid CompanyId, bool Enabled);
