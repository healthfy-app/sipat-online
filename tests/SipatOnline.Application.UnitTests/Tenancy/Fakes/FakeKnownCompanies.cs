using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The paid orders of the customers a test names, already as the real store finds them, and how many times it was asked.</summary>
internal sealed class FakeKnownCompanies : IKnownCompanies
{
    public List<KnownOrder> Rows { get; } = [];

    public int Asked { get; private set; }

    public Task<IReadOnlyList<KnownOrder>> OfAsync(IReadOnlyCollection<string> cnpjs, CancellationToken cancellationToken)
    {
        Asked++;
        return Task.FromResult<IReadOnlyList<KnownOrder>>([.. Rows.Where(row => cnpjs.Contains(row.Cnpj))]);
    }
}
