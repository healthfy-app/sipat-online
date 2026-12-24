namespace SipatOnline.Tenancy.Domain.Market;

/// <summary>A company of the market as it was typed. The size is a word: "small", "medium" or "unknown".</summary>
public sealed record MarketCompanyDraft(string? Name, int CityCode, string? Size, string? Contact, string? Source, string? SourceUrl, string? Note, string? Address = null,
    MarketFigures? Figures = null);
