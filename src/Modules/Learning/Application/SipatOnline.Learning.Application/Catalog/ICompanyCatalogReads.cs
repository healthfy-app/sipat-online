using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// The catalog as a company sees it, read already filtered by the database: only what the answer shows comes back,
/// never the whole library to be filtered in memory.
/// </summary>
public interface ICompanyCatalogReads
{
    /// <summary>The operation's published assuntos, but the ones given, by title.</summary>
    Task<IReadOnlyList<PlatformCourse>> PublishedSubjectsAsync(IReadOnlySet<Guid> except, CancellationToken cancellationToken);

    /// <summary>The library the request sees, but the videos given and the ones still being sent, newest first.</summary>
    Task<IReadOnlyList<PlatformLibraryVideo>> LibraryAsync(IReadOnlySet<Guid> except, CancellationToken cancellationToken);

    /// <summary>The videos a company sent itself, but the ones still being sent, newest first.</summary>
    Task<IReadOnlyList<PlatformCourseVideo>> OwnVideosAsync(Guid tenantId, CancellationToken cancellationToken);
}
