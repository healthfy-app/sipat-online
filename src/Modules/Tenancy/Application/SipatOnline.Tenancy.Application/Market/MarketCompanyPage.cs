using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>One page of the companies of the market, by name, and how many there are in all.</summary>
public sealed record MarketCompanyPage(int Total, IReadOnlyList<MarketCompany> Items);
