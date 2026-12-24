using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupLinks(PlatformDbContext db, IMemoryCache cache, IOptions<SignupOptions> options) : ISignupLinks
{
    public async Task<SignupAvailability> AvailabilityAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken) =>
        (await cache.GetOrCreateAsync(SignupCache.AvailabilityKey(tenant), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = options.Value.AvailabilityKept;
            return new SignupAvailability((await SignupDoorRows.ReadAsync(db, tenant, now, cancellationToken)).IsOpen, await db.SignupLinks.AsNoTracking()
                .OfCompany(tenant.Value).AnyAsync(link => !link.AtLogin && link.IsOpen && link.ExpiresAt > now && link.UsedCount < link.MaxPeople, cancellationToken));
        }))!;

    public async Task<SignupLinkRecord?> ByKeyAsync(TenantId tenant, string keyHash, CancellationToken cancellationToken) =>
        await db.SignupLinks.AsNoTracking().OfCompany(tenant.Value).SingleOrDefaultAsync(item => item.KeyHash == keyHash && !item.AtLogin, cancellationToken)
            is { } link ? SignupLinkRows.ToRecord(link) : null;

    public async Task<SignupLinkRecord?> ByIdAsync(Guid linkId, string keyHash, CancellationToken cancellationToken) =>
        await db.SignupLinks.AsNoTracking().SingleOrDefaultAsync(item => item.Id == linkId && item.KeyHash == keyHash, cancellationToken)
            is { } link ? SignupLinkRows.ToRecord(link) : null;

    public async Task<SignupLinkRecord> DoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken) =>
        SignupLinkRows.ToRecord(await SignupDoorRows.ReadAsync(db, tenant, now, cancellationToken));

    public Task KeepDoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken) =>
        SignupDoorRows.KeepAsync(db, tenant, now, cancellationToken);

    public Task CountMissAsync(Guid linkId, CancellationToken cancellationToken) =>
        db.SignupLinks.Where(item => item.Id == linkId).ExecuteUpdateAsync(set => set.SetProperty(item => item.Misses, item => item.Misses + 1), cancellationToken);
}
