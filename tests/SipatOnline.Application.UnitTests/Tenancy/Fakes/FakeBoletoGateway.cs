using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>What the gateway says of the boletos, as a test sets it.</summary>
internal sealed class FakeBoletoGateway : IBoletoGateway
{
    public bool Accepts { get; set; } = true;

    /// <summary>While true, no call is answered.</summary>
    public bool Down { get; set; }

    public IReadOnlyList<string> Paid { get; set; } = [];

    public byte[]? File { get; set; } = [1, 2, 3];

    public List<BoletoAccount> Tried { get; } = [];

    public Task<bool> AcceptsAsync(BoletoAccount account, CancellationToken cancellationToken)
    {
        Answer();
        Tried.Add(account);
        return Task.FromResult(Accepts);
    }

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
