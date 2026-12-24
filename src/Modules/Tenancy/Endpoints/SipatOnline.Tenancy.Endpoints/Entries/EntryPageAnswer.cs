using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Domain.Entries;
using SipatOnline.Tenancy.Endpoints.Orders;

namespace SipatOnline.Tenancy.Endpoints.Entries;

/// <summary>A page of the entries, where a WhatsApp conversation with a buyer opens, and the numbers around the list.</summary>
/// <param name="Counts">How many there are in each place, among the ones the search finds.</param>
/// <param name="Numbers">The numbers of the top, of all of them.</param>
internal sealed record EntryPageAnswer(string ChatAddress, IEnumerable<OrderLineAnswer> Items, int Offset, int Limit, int TotalCount, EntryCounts Counts, EntryNumbers Numbers)
{
    public static EntryPageAnswer Of(EntryPage page) => new(page.ChatAddress, page.Lines.Items.Select(OrderLineAnswer.Of), page.Lines.Offset, page.Lines.Limit,
        page.Lines.TotalCount, page.Counts, page.Numbers);
}
