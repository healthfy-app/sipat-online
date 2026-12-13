namespace SipatOnline.Tenancy.Application.Market;

/// <summary>
/// A company that could hold a SIPAT and is not a client: the operation found it, and keeps where it is, its size, how to
/// reach it and where each thing was read. It is a pin on the operation's map, nothing else: it opens no company.
/// </summary>
public sealed record MarketCompany(
    Guid Id,
    DateTimeOffset RegisteredAt,
    string Name,
    int CityCode,
    MarketCompanySize Size,
    string? Contact,
    string Source,
    string? SourceUrl,
    string? Note,
    string? Address = null,
    MarketFigures? Figures = null);
