using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Endpoints.Orders;

namespace SipatOnline.Tenancy.Endpoints.Entries;

/// <summary>Where a WhatsApp conversation with a buyer opens, and the orders that asked to come in before the payment.</summary>
internal sealed record EntryBookAnswer(string ChatAddress, IEnumerable<OrderLineAnswer> Entries)
{
    public static EntryBookAnswer Of(EntryBook book) => new(book.ChatAddress, book.Lines.Select(OrderLineAnswer.Of));
}
