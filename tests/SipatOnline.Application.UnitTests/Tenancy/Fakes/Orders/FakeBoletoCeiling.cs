using SipatOnline.Tenancy.Application.Orders.Boletos;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>A ceiling a test sets by hand: how many boletos are left, and who took the ones that were given.</summary>
internal sealed class FakeBoletoCeiling : IBoletoCeiling
{
    public int Left { get; set; } = int.MaxValue;

    public List<string?> Taken { get; } = [];

    public bool TryTake(string? address)
    {
        if (Left <= 0) return false;
        Left--;
        Taken.Add(address);
        return true;
    }
}
