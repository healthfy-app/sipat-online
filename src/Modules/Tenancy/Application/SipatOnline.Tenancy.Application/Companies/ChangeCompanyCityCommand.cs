namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The city is its IBGE code; null takes the company off the map. The contact and the address are what the map shows of it.</summary>
public sealed record ChangeCompanyCityCommand(Guid CompanyId, int? CityCode, string? Contact = null, string? Address = null);
