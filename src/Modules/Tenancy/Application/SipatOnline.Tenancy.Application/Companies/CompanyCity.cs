namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The city a company is in, as its IBGE code; null when the operation has not said it.</summary>
public sealed record CompanyCity(int? CityCode);
