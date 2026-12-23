using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The picture and the character of each person, changed in the request's context and saved by <see cref="SaveAsync"/>.</summary>
public sealed class EfProfileStore(PlatformDbContext db) : IProfileStore
{
    public async Task<ProfileOwner?> AccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        var owner = await db.Users.AsNoTracking().Where(user => user.Id == userId).Select(user => new { user.TenantId })
            .SingleOrDefaultAsync(cancellationToken);
        return owner is null ? null : new ProfileOwner(owner.TenantId);
    }

    public async Task KeepPictureAsync(
        Guid userId,
        Guid? tenantId,
        byte[] picture,
        string version,
        DateTimeOffset changedAt,
        CancellationToken cancellationToken)
    {
        var row = await db.UserPictures.SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (row is null) db.UserPictures.Add(row = new UserPictureEntity { UserId = userId });
        row.TenantId = tenantId;
        row.Data = picture;
        row.Version = version;
        row.UpdatedAt = changedAt;
    }

    public async Task<ProfileOwner?> FindPictureAsync(Guid userId, CancellationToken cancellationToken)
    {
        var row = await db.UserPictures.SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        return row is null ? null : new ProfileOwner(row.TenantId);
    }

    public void RemovePicture(Guid userId) => db.UserPictures.Remove(db.UserPictures.Local.Single(row => row.UserId == userId));

    public Task<bool> ModeratesAsync(TenantId tenantId, CompanyReach reach, Guid userId, CancellationToken cancellationToken) =>
        CompanyLevels.MayModerateAsync(db, tenantId.Value, reach, userId, cancellationToken);

    public async Task KeepAvatarAsync(Guid userId, Guid? tenantId, string look, DateTimeOffset changedAt, CancellationToken cancellationToken)
    {
        var row = await db.UserAvatars.SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (row is null) db.UserAvatars.Add(row = new UserAvatarEntity { UserId = userId });
        row.TenantId = tenantId;
        row.Look = look;
        row.UpdatedAt = changedAt;
    }

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
