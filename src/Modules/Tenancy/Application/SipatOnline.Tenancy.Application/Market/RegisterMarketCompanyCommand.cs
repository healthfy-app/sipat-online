namespace SipatOnline.Tenancy.Application.Market;

/// <summary>The size comes as the screen says it: "small" or "medium".</summary>
public sealed record RegisterMarketCompanyCommand(string? Name, int CityCode, string? Size, string? Contact, string? Source, string? SourceUrl, string? Note);
