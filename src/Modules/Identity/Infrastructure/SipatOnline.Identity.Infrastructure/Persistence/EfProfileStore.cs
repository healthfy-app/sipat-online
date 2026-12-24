using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfProfileStore(PlatformDbContext db) : IProfileStore
{
    public Task<ProfileOwner?> AccountAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users.Where(user => user.Id == userId)
            .Select(user => new ProfileOwner(user.TenantId == null ? null : new TenantId(user.TenantId.Value)))
            .SingleOrDefaultAsync(cancellationToken);

    public Task KeepPictureAsync(
        Guid userId,
        TenantId? tenantId,
        byte[] picture,
        string version,
        DateTimeOffset changedAt,
        CancellationToken cancellationToken) =>
        KeepAsync(
            new UserPictureEntity { UserId = userId, TenantId = tenantId?.Value, Data = picture, Version = version, UpdatedAt = changedAt },
            kept => db.UserPictures.Where(item => item.UserId == kept.UserId).ExecuteUpdateAsync(set => set
                .SetProperty(item => item.TenantId, kept.TenantId)
                .SetProperty(item => item.Data, kept.Data)
                .SetProperty(item => item.Version, kept.Version)
                .SetProperty(item => item.UpdatedAt, kept.UpdatedAt), cancellationToken),
            cancellationToken);

    public Task<ProfileOwner?> FindPictureAsync(Guid userId, CancellationToken cancellationToken) =>
        db.UserPictures.Where(item => item.UserId == userId)
            .Select(item => new ProfileOwner(item.TenantId == null ? null : new TenantId(item.TenantId.Value)))
            .SingleOrDefaultAsync(cancellationToken);

    public Task RemovePictureAsync(Guid userId, CancellationToken cancellationToken) =>
        db.UserPictures.Where(item => item.UserId == userId).ExecuteDeleteAsync(cancellationToken);

    public Task<bool> ModeratesAsync(TenantId tenantId, CompanyReach reach, Guid userId, CancellationToken cancellationToken) =>
        CompanyLevels.MayModerateAsync(db, tenantId.Value, reach, userId, cancellationToken);

    public Task KeepAvatarAsync(Guid userId, TenantId? tenantId, string look, DateTimeOffset changedAt, CancellationToken cancellationToken) =>
        KeepAsync(
            new UserAvatarEntity { UserId = userId, TenantId = tenantId?.Value, Look = look, UpdatedAt = changedAt },
            kept => db.UserAvatars.Where(item => item.UserId == kept.UserId).ExecuteUpdateAsync(set => set
                .SetProperty(item => item.TenantId, kept.TenantId)
                .SetProperty(item => item.Look, kept.Look)
                .SetProperty(item => item.UpdatedAt, kept.UpdatedAt), cancellationToken),
            cancellationToken);

    /// <summary>
    /// Puts a row in place of the one the person had, which is not read, or makes the first one. Two sent at the same
    /// moment may both find none: the second one then replaces the first, instead of failing.
    /// </summary>
    private async Task KeepAsync<TRow>(TRow row, Func<TRow, Task<int>> replaceAsync, CancellationToken cancellationToken)
        where TRow : class
    {
        if (await replaceAsync(row) > 0) return;
        db.Add(row);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            db.Entry(row).State = EntityState.Detached;
            await replaceAsync(row);
        }
    }
}
