namespace SipatOnline.Tenancy.Application.Companies;

/// <param name="MaxPeople">How many people the company may have, as it was sold; null takes the limit away.</param>
public sealed record ChangeCompanyPeopleLimitCommand(Guid CompanyId, int? MaxPeople);
