using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Tenancy.Endpoints.Quotes;

/// <summary>A page of the quotes of the site, and what the screen says of all the ones the search finds.</summary>
/// <param name="TotalCount">How many the list has: all of them, or only the ones of the last seven days.</param>
/// <param name="All">How many the search finds, whatever the list shows.</param>
/// <param name="LastWeek">How many were made in the last seven days.</param>
/// <param name="People">How many people they are for, added up.</param>
internal sealed record QuotePageAnswer(IEnumerable<QuoteRequestAnswer> Items, int Offset, int Limit, int TotalCount, int All, int LastWeek, long People)
{
    public static QuotePageAnswer Of(QuoteRequestPage page) => new(page.Requests.Items.Select(QuoteRequestAnswer.Of), page.Requests.Offset, page.Requests.Limit,
        page.Requests.TotalCount, page.Totals.All, page.Totals.Recent, page.Totals.People);
}
