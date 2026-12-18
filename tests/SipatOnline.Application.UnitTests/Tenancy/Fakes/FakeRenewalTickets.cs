using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>Renewal tickets a test can read: the company's id after a word.</summary>
internal sealed class FakeRenewalTickets : IRenewalTickets
{
    private const string Prefix = "renewal-";

    public string Issue(Guid companyId) => Prefix + companyId.ToString("N");

    public Guid? Read(string? ticket) =>
        ticket is not null && ticket.StartsWith(Prefix, StringComparison.Ordinal) && Guid.TryParseExact(ticket[Prefix.Length..], "N", out var id) ? id : null;
}
