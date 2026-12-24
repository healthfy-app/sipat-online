using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The trainings of the catalog, each with its lessons, videos and games.</summary>
public interface ICourseReads
{
    /// <summary>Every training, by title.</summary>
    Task<IReadOnlyList<PlatformCourse>> ListAsync(CancellationToken cancellationToken);

    Task<PlatformCourse?> FindAsync(Guid courseId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid courseId, CancellationToken cancellationToken);
}
