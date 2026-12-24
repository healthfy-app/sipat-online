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
        db.Users.Where(user => user.Id == userId).Select(user => new ProfileOwner(user.TenantId)).SingleOrDefaultAsync(cancellationToken);

    public async Task KeepPictureAsync(
        Guid userId,
        Guid? tenantId,
        byte[] picture,
        string version,
        DateTimeOffset changedAt,
        CancellationToken cancellationToken)
    {
        // the old picture is replaced without being read
        var replaced = await db.UserPictures.Where(item => item.UserId == userId).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.TenantId, tenantId)
            .SetProperty(item => item.Data, picture)
            .SetProperty(item => item.Version, version)
            .SetProperty(item => item.UpdatedAt, changedAt), cancellationToken);
        if (replaced > 0) return;
        db.UserPictures.Add(new UserPictureEntity { UserId = userId, TenantId = tenantId, Data = picture, Version = version, UpdatedAt = changedAt });
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<ProfileOwner?> FindPictureAsync(Guid userId, CancellationToken cancellationToken) =>
        db.UserPictures.Where(item => item.UserId == userId).Select(item => new ProfileOwner(item.TenantId)).SingleOrDefaultAsync(cancellationToken);

    public Task RemovePictureAsync(Guid userId, CancellationToken cancellationToken) =>
        db.UserPictures.Where(item => item.UserId == userId).ExecuteDeleteAsync(cancellationToken);

    public Task<bool> ModeratesAsync(TenantId tenantId, CompanyReach reach, Guid userId, CancellationToken cancellationToken) =>
        CompanyLevels.MayModerateAsync(db, tenantId.Value, reach, userId, cancellationToken);

    public async Task KeepAvatarAsync(Guid userId, Guid? tenantId, string look, DateTimeOffset changedAt, CancellationToken cancellationToken)
    {
        var replaced = await db.UserAvatars.Where(item => item.UserId == userId).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.TenantId, tenantId)
            .SetProperty(item => item.Look, look)
            .SetProperty(item => item.UpdatedAt, changedAt), cancellationToken);
        if (replaced > 0) return;
        db.UserAvatars.Add(new UserAvatarEntity { UserId = userId, TenantId = tenantId, Look = look, UpdatedAt = changedAt });
        await db.SaveChangesAsync(cancellationToken);
    }
}
