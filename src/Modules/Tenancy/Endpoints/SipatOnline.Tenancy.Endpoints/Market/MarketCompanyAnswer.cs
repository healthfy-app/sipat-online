using SipatOnline.Tenancy.Application.Market;

namespace SipatOnline.Tenancy.Endpoints.Market;

/// <summary>A company of the market in the map's list, with what is known of it.</summary>
internal sealed record MarketCompanyAnswer(
    Guid Id,
    DateTimeOffset RegisteredAt,
    string Name,
    int CityCode,
    string Size,
    string? Contact,
    string Source,
    string? SourceUrl,
    string? Note,
    string? Address,
    int? Activity,
    long? Capital,
    int? OpenedIn,
    int? Employees)
{
    public static MarketCompanyAnswer Of(MarketCompany company) => new(
        company.Id,
        company.RegisteredAt,
        company.Name,
        company.CityCode,
        company.Size.ToString().ToLowerInvariant(),
        company.Contact,
        company.Source,
        company.SourceUrl,
        company.Note,
        company.Address,
        company.Figures?.Activity,
        company.Figures?.Capital,
        company.Figures?.OpenedIn,
        company.Figures?.Employees);
}
