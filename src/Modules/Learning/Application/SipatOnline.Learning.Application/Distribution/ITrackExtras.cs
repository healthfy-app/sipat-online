using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The extras of a course that reach a company's track it was delivered to before.</summary>
public interface ITrackExtras
{
    /// <summary>
    /// Brings to the track only the extras added to or taken out of its course, when that is safe; false, touching nothing,
    /// when the track has no published content or the change is not only extras.
    /// </summary>
    Task<bool> MergeAsync(Guid tenantId, Guid trackId, PlatformCourse course, CancellationToken token);
}
