namespace SipatOnline.Learning.Application.Catalog.Covers;

/// <summary>The picture of each training of the catalog.</summary>
public interface ICourseCoverStore
{
    /// <summary>Null when the training has none.</summary>
    Task<PlatformCourseCover?> FindAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>False when there is no such training.</summary>
    Task<bool> SetAsync(Guid courseId, PlatformCourseCover cover, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>False when there is no such training.</summary>
    Task<bool> RemoveAsync(Guid courseId, CancellationToken cancellationToken);
}
