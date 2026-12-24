using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>One's own profile, and the pictures of the people, as the pages read them.</summary>
public interface IProfileQueries
{
    /// <summary>The profile of an active account; null when there is none.</summary>
    Task<MyProfile?> MineAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Someone's picture, of the company given or (<paramref name="company"/> null) of any. Null when there is none.</summary>
    Task<byte[]?> PictureAsync(Guid userId, TenantId? company, CancellationToken cancellationToken);
}
