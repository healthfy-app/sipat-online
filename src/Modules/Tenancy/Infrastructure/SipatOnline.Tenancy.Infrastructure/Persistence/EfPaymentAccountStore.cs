using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Domain.Payments;
using SipatOnline.Tenancy.Infrastructure.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfPaymentAccountStore(PlatformDbContext db, PaymentVault vault) : IPaymentAccountStore
{
    public bool CanKeep => vault.IsOn;

    public async Task<PaymentAccount?> FindAsync(CancellationToken cancellationToken)
    {
        if (!vault.IsOn) return null;
        var seal = await db.PaymentAccounts.AsNoTracking().Where(row => row.Id == PaymentAccountEntity.AsaasId).Select(row => row.Seal)
            .SingleOrDefaultAsync(cancellationToken);
        return seal is not null && vault.Open(seal) is { } text ? JsonSerializer.Deserialize<PaymentAccount>(text) : null;
    }

    public async Task SaveAsync(PaymentAccount account, CancellationToken cancellationToken)
    {
        var row = await RowAsync(cancellationToken);
        if (row is null) db.PaymentAccounts.Add(row = new PaymentAccountEntity { Id = PaymentAccountEntity.AsaasId });
        row.Seal = vault.Seal(JsonSerializer.Serialize(account));
        row.ConnectedAt = account.ConnectedAt;
        // the signs are of the account that was there; this one was let in a moment ago
        (row.NoticeAt, row.AnsweredAt, row.FailedAt, row.Failure) = (null, account.ConnectedAt, null, null);
        (row.ChargedAt, row.ChargeFailedAt) = (null, null);
        // one save for the account and the audit written before it
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SetWaysAsync(PaymentWays ways, CancellationToken cancellationToken)
    {
        if (await RowAsync(cancellationToken) is not { } row || vault.Open(row.Seal) is not { } text ||
            JsonSerializer.Deserialize<PaymentAccount>(text) is not { } account)
        {
            return;
        }

        // the ways go inside the seal with the rest of the account; the signs of the account stay as they were
        row.Seal = vault.Seal(JsonSerializer.Serialize(account with { Ways = ways }));
        // one save for the ways and the audit written before it
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(CancellationToken cancellationToken)
    {
        if (await RowAsync(cancellationToken) is { } row) db.PaymentAccounts.Remove(row);
        await db.SaveChangesAsync(cancellationToken);
    }

    private Task<PaymentAccountEntity?> RowAsync(CancellationToken cancellationToken) =>
        db.PaymentAccounts.SingleOrDefaultAsync(row => row.Id == PaymentAccountEntity.AsaasId, cancellationToken);
}
