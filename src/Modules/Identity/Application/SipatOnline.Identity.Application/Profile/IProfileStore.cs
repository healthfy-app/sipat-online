using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>What a person keeps of themselves on the platform: their picture and their character. Saved by <see cref="SaveAsync"/>.</summary>
public interface IProfileStore
{
    /// <summary>The company of the account, or null when there is no such account.</summary>
    Task<ProfileOwner?> AccountAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Puts the picture in place of the one the person had, if any.</summary>
    Task KeepPictureAsync(Guid userId, Guid? tenantId, byte[] picture, string version, DateTimeOffset changedAt, CancellationToken cancellationToken);

    /// <summary>The company of the picture someone has, kept to be removed by <see cref="RemovePicture"/>; null when they have none.</summary>
    Task<ProfileOwner?> FindPictureAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Removes the picture <see cref="FindPictureAsync"/> found.</summary>
    void RemovePicture(Guid userId);

    /// <summary>Whether someone is one whose words and picture whoever has this reach moderates.</summary>
    Task<bool> ModeratesAsync(TenantId tenantId, CompanyReach reach, Guid userId, CancellationToken cancellationToken);

    /// <summary>Puts the character in place of the one the person had, if any.</summary>
    Task KeepAvatarAsync(Guid userId, Guid? tenantId, string look, DateTimeOffset changedAt, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}
