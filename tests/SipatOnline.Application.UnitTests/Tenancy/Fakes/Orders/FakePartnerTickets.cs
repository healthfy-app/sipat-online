using SipatOnline.Tenancy.Application.Orders.Buyers;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>Purchase tickets a test can read: a word and a number, each one remembering its partner.</summary>
internal sealed class FakePartnerTickets : IPartnerTickets
{
    private readonly Dictionary<string, Guid> issued = [];

    public string Issue(Guid partnerId)
    {
        var ticket = $"partner-{issued.Count + 1}";
        issued[ticket] = partnerId;
        return ticket;
    }

    public Guid? Read(string? ticket) => ticket is not null && issued.TryGetValue(ticket, out var partner) ? partner : null;
}
