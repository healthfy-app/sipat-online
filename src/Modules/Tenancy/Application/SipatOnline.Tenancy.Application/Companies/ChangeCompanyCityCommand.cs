namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The city is its IBGE code; null takes the company off the map.</summary>
public sealed record ChangeCompanyCityCommand(Guid CompanyId, int? CityCode);
