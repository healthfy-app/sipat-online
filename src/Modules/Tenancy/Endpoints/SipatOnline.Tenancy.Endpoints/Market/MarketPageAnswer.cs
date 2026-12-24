using SipatOnline.Tenancy.Application.Market;

namespace SipatOnline.Tenancy.Endpoints.Market;

/// <summary>A page of the companies of the market, and how many there are in all.</summary>
internal sealed record MarketPageAnswer(int Total, IEnumerable<MarketCompanyAnswer> Items)
{
    public static MarketPageAnswer Of(MarketCompanyPage page) => new(page.Total, page.Items.Select(MarketCompanyAnswer.Of));
}
