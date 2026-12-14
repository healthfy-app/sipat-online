using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The boletos that never reached their order, as a test says there are.</summary>
internal sealed class FakeLooseBoletos : ILooseBoletos
{
    public bool IsThere { get; set; }

    /// <summary>Whether the gateway takes one back when asked.</summary>
    public bool Leaves { get; set; } = true;

    /// <summary>The orders whose loose boletos were taken back.</summary>
    public List<Guid> Cleared { get; } = [];

    public bool IsAsked(SiteOrder order) => IsThere;

    public Task<bool> TakeBackAsync(SiteOrder order, string? paidBy = null)
    {
        if (!IsThere) return Task.FromResult(true);
        if (!Leaves) return Task.FromResult(false);
        IsThere = false;
        Cleared.Add(order.Id);
        return Task.FromResult(true);
    }
}
