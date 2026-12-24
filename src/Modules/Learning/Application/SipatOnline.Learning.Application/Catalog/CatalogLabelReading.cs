using SipatOnline.Learning.Application.Categories;
using SipatOnline.Learning.Application.Subjects;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>Reads how the library is sorted, so whoever searches the videos offered to them can filter as the operation does.</summary>
public sealed class CatalogLabelReading(ICategoryStore categories, ISubjectStore subjects, IVideoSubjectStore videos)
{
    public async Task<CatalogLabels> ReadAsync(IReadOnlyCollection<Guid> offered, CancellationToken cancellationToken) => new(
        await categories.ListAsync(cancellationToken),
        await subjects.ListAsync(cancellationToken),
        await videos.OfVideosAsync(offered, cancellationToken));
}
