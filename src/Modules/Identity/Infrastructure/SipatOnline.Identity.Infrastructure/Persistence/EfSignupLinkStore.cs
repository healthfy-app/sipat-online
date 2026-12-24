using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>Every change forgets what the login page was told about the company's ways in, so a closed link closes at once.</summary>
public sealed class EfSignupLinkStore(PlatformDbContext db, IMemoryCache cache, AfterCommit afterCommit) : ISignupLinkStore
{
    public Task<int> CountLinksAsync(TenantId tenant, CancellationToken cancellationToken) =>
        db.SignupLinks.OfCompany(tenant.Value).CountAsync(item => !item.AtLogin, cancellationToken);

    public async Task<SignupLinkRecord?> FindAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken) =>
        await db.SignupLinks.AsNoTracking().OfCompany(tenant.Value).SingleOrDefaultAsync(item => item.Id == linkId && !item.AtLogin, cancellationToken) is { } row
            ? SignupLinkRows.ToRecord(row)
            : null;

    public async Task<SignupLinkRecord> KeptDoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await SignupDoorRows.KeepAsync(db, tenant, now, cancellationToken);
        return SignupLinkRows.ToRecord(await SignupDoorRows.ReadAsync(db, tenant, now, cancellationToken));
    }

    public Task<bool> KeyTakenAsync(string keyHash, Guid exceptLinkId, CancellationToken cancellationToken) =>
        db.SignupLinks.AcrossCompanies().AnyAsync(item => item.KeyHash == keyHash && item.Id != exceptLinkId, cancellationToken);

    public Task<Result<Done>> AddAsync(SignupLinkRecord link, CancellationToken cancellationToken)
    {
        db.SignupLinks.Add(SignupLinkRows.NewRow(link));
        return SaveAsync(link.TenantId, cancellationToken);
    }

    public async Task<Result<Done>> UpdateAsync(SignupLinkRecord link, CancellationToken cancellationToken)
    {
        if (await db.SignupLinks.OfCompany(link.TenantId.Value).SingleOrDefaultAsync(item => item.Id == link.Id, cancellationToken) is not { } row)
            return SignupLinkErrors.NotFound;
        SignupLinkRows.CopyTo(link, row);
        return await SaveAsync(link.TenantId, cancellationToken);
    }

    public async Task RemoveAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken)
    {
        await db.SignupLinks.OfCompany(tenant.Value).Where(item => item.Id == linkId && !item.AtLogin).ExecuteDeleteAsync(cancellationToken);
        ForgetAvailability(tenant);
    }

    private async Task<Result<Done>> SaveAsync(TenantId tenant, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        // another link took the same key a moment before
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            return SignupLinkErrors.KeyTaken;
        }

        ForgetAvailability(tenant);
        return Done.Success;
    }

    private void ForgetAvailability(TenantId tenant) => afterCommit.Run(() => cache.Remove(SignupCache.AvailabilityKey(tenant)));
}
