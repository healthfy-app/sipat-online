using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>What is missing at the gateway, as a test sets it; each visit is noted in the journal shared with the audit.</summary>
internal sealed class FakePaymentAccountDesk(List<string> journal) : IPaymentAccountDesk
{
    public PaymentStanding Standing { get; set; } = new(AccountApproval.Approved, true, true);

    public Task<PaymentStanding> PrepareAsync(PaymentAccount account, bool isNew, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        journal.Add(isNew ? "prepared new" : "prepared");
        return Task.FromResult(Standing);
    }

    public Task LeaveAsync(PaymentAccount account, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        journal.Add("left");
        return Task.CompletedTask;
    }
}
