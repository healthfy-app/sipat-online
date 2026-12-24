using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>The subject areas of the library, in the order the operation made them.</summary>
public interface ICategoryStore
{
    Task<IReadOnlyList<CourseCategory>> ListAsync(CancellationToken cancellationToken);

    /// <summary>How many trainings are in each category that has some.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CourseCountsAsync(CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid categoryId, CancellationToken cancellationToken);

    /// <summary>The same, and whoever deletes it waits until the caller's transaction ends.</summary>
    Task<bool> HoldAsync(Guid categoryId, CancellationToken cancellationToken);

    /// <summary>
    /// The category of this name, whatever its case, other than <paramref name="except"/>. Nobody else gives a name until the caller's transaction ends:
    /// of two given the same one at the same moment, the second finds the first.
    /// </summary>
    Task<CourseCategory?> HoldNamedAsync(string name, Guid? except, CancellationToken cancellationToken);

    /// <summary>Puts it after the others.</summary>
    Task AddAsync(CourseCategory category, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>False when it is not there.</summary>
    Task<bool> RenameAsync(CourseCategory category, CancellationToken cancellationToken);

    /// <summary>Its trainings stay, in no category. The one that left; null when it is not there.</summary>
    Task<CourseCategory?> DeleteAsync(Guid categoryId, CancellationToken cancellationToken);
}
