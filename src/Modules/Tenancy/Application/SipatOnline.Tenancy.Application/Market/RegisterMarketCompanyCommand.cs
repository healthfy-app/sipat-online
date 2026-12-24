using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>The size comes as the screen says it: "small", "medium" or "unknown".</summary>
public sealed record RegisterMarketCompanyCommand(string? Name, int CityCode, string? Size, string? Contact, string? Source, string? SourceUrl, string? Note, string? Address = null,
    MarketFigures? Figures = null)
{
    public MarketCompanyDraft ToDraft() => new(Name, CityCode, Size, Contact, Source, SourceUrl, Note, Address, Figures);
}
