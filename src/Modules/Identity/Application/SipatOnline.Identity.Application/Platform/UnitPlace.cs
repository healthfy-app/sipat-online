namespace SipatOnline.Identity.Application.Platform;

/// <summary>An active unit of a company and the city it is in (its IBGE code), null until the operation says it.</summary>
public sealed record UnitPlace(Guid Id, Guid CompanyId, string Name, int? CityCode, string? Contact, string? Address);
