namespace SipatOnline.Tenancy.Endpoints.Market;

public sealed record MarketCompanyRequest(string? Name, int CityCode, string? Size, string? Contact, string? Source, string? SourceUrl, string? Note);
