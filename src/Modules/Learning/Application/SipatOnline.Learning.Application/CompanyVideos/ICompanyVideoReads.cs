using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The videos a company sent itself: only its own are read, never the whole library.</summary>
public interface ICompanyVideoReads
{
    /// <summary>Its videos, but the ones still being sent, newest first.</summary>
    Task<IReadOnlyList<PlatformCourseVideo>> ListAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>The titles of the company's trainings that have each of these videos, of the trainings whoever asks sees.</summary>
    Task<ILookup<Guid, string>> TrainingsWithAsync(Guid companyId, IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken);
}
