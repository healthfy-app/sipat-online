using SipatOnline.Tenancy.Application.Market;
using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Tenancy.Endpoints.Market;

public sealed record MarketCompanyRequest(string? Name, int CityCode, string? Size, string? Contact, string? Source, string? SourceUrl, string? Note, string? Address,
    int? Activity, long? Capital, int? OpenedIn, int? Employees)
{
    public RegisterMarketCompanyCommand Command() => new(Name, CityCode, Size, Contact, Source, SourceUrl, Note, Address,
        new MarketFigures(Activity, Capital, OpenedIn, Employees));
}
