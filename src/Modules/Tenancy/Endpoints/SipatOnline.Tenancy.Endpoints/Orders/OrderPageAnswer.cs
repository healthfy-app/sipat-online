using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Application.Entries;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>A page of the orders of the site.</summary>
internal sealed record OrderPageAnswer(IEnumerable<OrderLineAnswer> Items, int Offset, int Limit, int TotalCount)
{
    public static OrderPageAnswer Of(Page<EntryLine> page) => new(page.Items.Select(OrderLineAnswer.Of), page.Offset, page.Limit, page.TotalCount);
}
