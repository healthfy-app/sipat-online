using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>The category of a name: a new one, or the one there already was.</summary>
public sealed record KeptCategory(CourseCategory Category, bool IsNew);
