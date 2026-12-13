using SipatOnline.Tenancy.Application.Market;

namespace SipatOnline.Tenancy.Endpoints.Market;

public sealed record MarketCompanyRequest(string? Name, int CityCode, string? Size, string? Contact, string? Source, string? SourceUrl, string? Note, string? Address)
{
    public RegisterMarketCompanyCommand Command() => new(Name, CityCode, Size, Contact, Source, SourceUrl, Note, Address);
}
