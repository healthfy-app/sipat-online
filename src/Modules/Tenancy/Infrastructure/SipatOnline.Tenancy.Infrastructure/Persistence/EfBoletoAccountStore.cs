using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The account of the boletos, sealed by the same key as the other one and in a row of its own.</summary>
public sealed class EfBoletoAccountStore(PlatformDbContext db, PaymentVault vault) : IBoletoAccountStore
{
    public bool CanKeep => vault.IsOn;

    public async Task<BoletoAccount?> FindAsync(CancellationToken cancellationToken)
    {
        if (!vault.IsOn) return null;
        var seal = await db.PaymentAccounts.AsNoTracking().Where(row => row.Id == PaymentAccountEntity.BoletoId).Select(row => row.Seal)
            .SingleOrDefaultAsync(cancellationToken);
        return Open(seal);
    }

    public async Task SaveAsync(BoletoAccount account, CancellationToken cancellationToken)
    {
        var row = await RowAsync(cancellationToken);
        var before = Open(row?.Seal);
        if (row is null) db.PaymentAccounts.Add(row = new PaymentAccountEntity { Id = PaymentAccountEntity.BoletoId });
        row.Seal = vault.Seal(JsonSerializer.Serialize(account));
        row.ConnectedAt = account.ConnectedAt;
        // the signs are of the account that was there; with other days to fall due, it is still the same one
        if (before?.ClientId != account.ClientId || before.ClientSecret != account.ClientSecret)
        {
            (row.NoticeAt, row.AnsweredAt, row.FailedAt, row.Failure) = (null, account.ConnectedAt, null, null);
            (row.ChargedAt, row.ChargeFailedAt) = (null, null);
        }

        // one save for the account and the audit written before it
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(CancellationToken cancellationToken)
    {
        if (await RowAsync(cancellationToken) is { } row) db.PaymentAccounts.Remove(row);
        await db.SaveChangesAsync(cancellationToken);
    }

    private BoletoAccount? Open(string? seal) =>
        seal is not null && vault.Open(seal) is { } text ? JsonSerializer.Deserialize<BoletoAccount>(text) : null;

    private Task<PaymentAccountEntity?> RowAsync(CancellationToken cancellationToken) =>
        db.PaymentAccounts.SingleOrDefaultAsync(row => row.Id == PaymentAccountEntity.BoletoId, cancellationToken);
}
