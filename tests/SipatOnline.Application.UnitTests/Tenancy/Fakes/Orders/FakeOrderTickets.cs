using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>Tickets a test can read: the order's id after a word.</summary>
internal sealed class FakeOrderTickets : ISiteOrderTickets
{
    private const string Prefix = "ticket-";

    public string Issue(Guid orderId) => Prefix + orderId.ToString("N");

    public Guid? Read(string? ticket) =>
        ticket is not null && ticket.StartsWith(Prefix, StringComparison.Ordinal) && Guid.TryParseExact(ticket[Prefix.Length..], "N", out var id) ? id : null;
}
