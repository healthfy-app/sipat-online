using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The signs are columns of the account's own row: without an account there is no row, and each write touches nothing.</summary>
public sealed class EfPaymentPulse(PlatformDbContext db, TimeProvider clock) : IPaymentPulse
{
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

    private IQueryable<PaymentAccountEntity> Row => db.PaymentAccounts.Where(row => row.Id == PaymentAccountEntity.AsaasId);
}
