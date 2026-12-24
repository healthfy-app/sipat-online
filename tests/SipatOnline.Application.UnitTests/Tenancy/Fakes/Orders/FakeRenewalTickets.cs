using SipatOnline.Tenancy.Application.Orders.Renewals;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>Renewal tickets a test can read: a word and a number, each one remembering what it carries.</summary>
internal sealed class FakeRenewalTickets : IRenewalTickets
{
    private readonly Dictionary<string, RenewalTicketData> issued = [];

    public string Issue(RenewalTicketData data)
    {
        var ticket = $"renewal-{issued.Count + 1}";
        issued[ticket] = data;
        return ticket;
    }

    /// <summary>A ticket of the company, with nobody named in it.</summary>
    public string Issue(Guid companyId) => Issue(new RenewalTicketData(companyId, null, null));

    public RenewalTicketData? Read(string? ticket) => ticket is not null ? issued.GetValueOrDefault(ticket) : null;
}
