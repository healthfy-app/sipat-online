using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Npgsql;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>
/// The links read here stay tracked until they are saved, and every save forgets what the login page was told about the
/// company's ways in, so a closed link closes at once.
/// </summary>
public sealed class EfSignupLinkStore(PlatformDbContext db, IMemoryCache cache, AfterCommit afterCommit) : ISignupLinkStore
{
    private readonly Dictionary<Guid, SignupLinkEntity> tracked = [];

    public Task<int> CountLinksAsync(TenantId tenant, CancellationToken cancellationToken) =>
        db.SignupLinks.OfCompany(tenant.Value).CountAsync(item => !item.AtLogin, cancellationToken);

    public async Task<SignupLinkRecord?> FindAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken)
    {
        var row = await db.SignupLinks.OfCompany(tenant.Value).SingleOrDefaultAsync(item => item.Id == linkId && !item.AtLogin, cancellationToken);
        return row is null ? null : Track(row);
    }

    public async Task<SignupLinkRecord> KeptDoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await SignupDoorRows.KeepAsync(db, tenant, now, cancellationToken);
        return Track(await db.SignupLinks.OfCompany(tenant.Value).SingleAsync(item => item.AtLogin, cancellationToken));
    }

    public Task<bool> KeyTakenAsync(string keyHash, Guid exceptLinkId, CancellationToken cancellationToken) =>
        db.SignupLinks.AcrossCompanies().AnyAsync(item => item.KeyHash == keyHash && item.Id != exceptLinkId, cancellationToken);

    public async Task SaveAsync(SignupLinkRecord link, CancellationToken cancellationToken)
    {
        Put(link);
        await db.SaveChangesAsync(cancellationToken);
        ForgetAvailability(link);
    }

    public async Task<bool> SaveKeyAsync(SignupLinkRecord link, CancellationToken cancellationToken)
    {
        try
        {
            await SaveAsync(link, cancellationToken);
            return true;
        }
        // another link took the same key a moment before
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            tracked.Clear();
            return false;
        }
    }

    public async Task RemoveAsync(SignupLinkRecord link, CancellationToken cancellationToken)
    {
        db.SignupLinks.Remove(tracked[link.Id]);
        await db.SaveChangesAsync(cancellationToken);
        ForgetAvailability(link);
    }

    private void ForgetAvailability(SignupLinkRecord link) =>
        afterCommit.Run(() => cache.Remove(SignupCache.AvailabilityKey(link.TenantId)));

    private SignupLinkRecord Track(SignupLinkEntity row)
    {
        tracked[row.Id] = row;
        return SignupLinkRows.ToRecord(row);
    }

    private void Put(SignupLinkRecord link)
    {
        if (tracked.TryGetValue(link.Id, out var row))
        {
            SignupLinkRows.CopyTo(link, row);
            return;
        }

        row = SignupLinkRows.NewRow(link);
        tracked[link.Id] = row;
        db.SignupLinks.Add(row);
    }
}
