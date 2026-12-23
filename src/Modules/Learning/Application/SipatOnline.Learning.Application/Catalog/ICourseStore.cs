using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The changes to the trainings of the catalog.</summary>
public interface ICourseStore
{
    Task AddAsync(PlatformCourse course, CancellationToken cancellationToken);

    /// <summary>False when there is no such training.</summary>
    Task<bool> UpdateAsync(Guid courseId, CourseDetails details, CancellationToken cancellationToken);

    /// <summary>Puts it in a category, or in none. False when there is no such training.</summary>
    Task<bool> SetCategoryAsync(Guid courseId, Guid? categoryId, CancellationToken cancellationToken);

    /// <summary>Offers it whole as a ready SIPAT, or stops offering it. False when there is no such training.</summary>
    Task<bool> SetReadySipatAsync(Guid courseId, bool ready, CancellationToken cancellationToken);

    /// <summary>
    /// Adds <paramref name="copy"/> with everything the source holds: its lessons, videos, games (between the videos and
    /// in the middle of them) and picture.
    /// </summary>
    Task DuplicateAsync(Guid sourceCourseId, PlatformCourse copy, CancellationToken cancellationToken);

    /// <summary>Deletes a training with its lessons, picture and links. Videos stay in the library. False when there is no such training.</summary>
    Task<bool> DeleteAsync(Guid courseId, CancellationToken cancellationToken);
}
