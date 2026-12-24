namespace SipatOnline.Identity.Contracts;

/// <summary>Someone of a company: the name of their unit, whether they administrate it and whether they can sign in.</summary>
public sealed record CompanyPerson(Guid Id, string Name, string Login, Guid CompanyId, string? Unit, bool IsAdministrator, bool IsActive);
