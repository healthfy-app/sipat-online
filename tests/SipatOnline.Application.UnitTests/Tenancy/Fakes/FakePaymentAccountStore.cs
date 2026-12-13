using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The account in memory; a save, a removal and a change of the card are noted in the journal shared with the audit.</summary>
internal sealed class FakePaymentAccountStore(List<string> journal) : IPaymentAccountStore
{
    public bool CanKeep { get; set; } = true;

    public PaymentAccount? Kept { get; private set; }

    public Task<PaymentAccount?> FindAsync(CancellationToken cancellationToken) => Task.FromResult(Kept);

    public Task SaveAsync(PaymentAccount account, CancellationToken cancellationToken)
    {
        Kept = account;
        journal.Add("saved");
        return Task.CompletedTask;
    }

    public Task SetCardAsync(CardTerms? card, CancellationToken cancellationToken)
    {
        Kept = Kept! with { Card = card };
        journal.Add(card is null ? "card off" : "card on");
        return Task.CompletedTask;
    }

    public Task RemoveAsync(CancellationToken cancellationToken)
    {
        Kept = null;
        journal.Add("removed");
        return Task.CompletedTask;
    }
}
