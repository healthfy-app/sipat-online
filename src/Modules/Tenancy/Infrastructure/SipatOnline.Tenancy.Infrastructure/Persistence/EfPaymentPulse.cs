using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The signs are columns of the account's own row: without an account there is no row, and each write touches nothing.</summary>
public class EfPaymentPulse(PlatformDbContext db, TimeProvider clock) : IPaymentPulse
{
    /// <summary>Which of the accounts the signs are of.</summary>
    protected virtual int Account => PaymentAccountEntity.CheckoutId;

    public Task<PaymentPulse?> ReadAsync(CancellationToken cancellationToken) => Row.AsNoTracking()
        .Select(row => new PaymentPulse(row.NoticeAt, row.AnsweredAt, row.FailedAt, (PaymentFailure?)row.Failure, row.ChargedAt,
            row.ChargeFailedAt))
        .SingleOrDefaultAsync(cancellationToken);

    public Task NoticedAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return Row.ExecuteUpdateAsync(set => set.SetProperty(row => row.NoticeAt, now), cancellationToken);
    }

    public Task AnsweredAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return Row.ExecuteUpdateAsync(set => set.SetProperty(row => row.AnsweredAt, now), cancellationToken);
    }

    public Task ChargedAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return Row.ExecuteUpdateAsync(set => set.SetProperty(row => row.AnsweredAt, now).SetProperty(row => row.ChargedAt, now), cancellationToken);
    }

    public Task FailedAsync(PaymentFailure failure, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return failure is PaymentFailure.Charge
            ? Row.ExecuteUpdateAsync(set => set.SetProperty(row => row.ChargeFailedAt, now), cancellationToken)
            : Row.ExecuteUpdateAsync(set => set.SetProperty(row => row.FailedAt, now).SetProperty(row => row.Failure, (int)failure), cancellationToken);
    }

    private IQueryable<PaymentAccountEntity> Row
    {
        get
        {
            var account = Account;
            return db.PaymentAccounts.Where(row => row.Id == account);
        }
    }
}
