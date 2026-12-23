using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>How the library is sorted: its categories, its assuntos and the assuntos of each video.</summary>
public sealed record CatalogLabels(
    IReadOnlyList<CourseCategory> Categories, IReadOnlyList<VideoSubject> Subjects, IReadOnlyList<VideoSubjects> VideoSubjects);
