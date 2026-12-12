using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupSeats(PlatformDbContext db) : ISignupSeats
{
    public Task<DomainError?> RefusalAsync(Guid tenant, int adding, bool told, CancellationToken cancellationToken) =>
        PeopleLimit.CheckAsync(db, tenant, adding, cancellationToken, told);
}
