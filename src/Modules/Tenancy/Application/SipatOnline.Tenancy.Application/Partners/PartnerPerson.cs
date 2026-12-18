namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>Someone of a partner's company: their company, their unit, whether they administrate it and whether they can sign in.</summary>
public sealed record PartnerPerson(Guid Id, string Name, string Login, Guid CompanyId, string CompanyName, string? Unit, bool Administrator, bool IsActive);
