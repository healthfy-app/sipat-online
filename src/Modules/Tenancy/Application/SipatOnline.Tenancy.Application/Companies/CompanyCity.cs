namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The city a company is in, as its IBGE code, null when the operation has not said it; with how to reach it and where.</summary>
public sealed record CompanyCity(int? CityCode, string? Contact, string? Address);
