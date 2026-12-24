using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Application.Orders.Charging;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>What the gateway says of the boletos, as a test sets it.</summary>
internal sealed class FakeBoletoGateway : IBoletoGateway
{
    /// <summary>While true, no call is answered.</summary>
    public bool Down { get; set; }

    public IReadOnlyList<string> Paid { get; set; } = [];

    public byte[]? File { get; set; } = [1, 2, 3];

    public Task<IReadOnlyList<string>> PaidSinceAsync(DateOnly day, CancellationToken cancellationToken)
    {
        Answer();
        return Task.FromResult(Paid);
    }

    public Task<byte[]?> FileAsync(string chargeId, CancellationToken cancellationToken)
    {
        Answer();
        return Task.FromResult(File);
    }

    private void Answer()
    {
        if (Down) throw new PaymentGatewayException("down");
    }
}
