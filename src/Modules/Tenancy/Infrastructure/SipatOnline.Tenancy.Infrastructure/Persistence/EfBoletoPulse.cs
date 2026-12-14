using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The signs of the account of the boletos, in its own row.</summary>
public sealed class EfBoletoPulse(PlatformDbContext db, TimeProvider clock) : EfPaymentPulse(db, clock), IBoletoPulse
{
    protected override int Account => PaymentAccountEntity.BoletoId;
}
