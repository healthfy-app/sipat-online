using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Categories;

/// <param name="CourseCount">How many trainings are in it, where the page shows that; 0 elsewhere.</param>
public sealed record CourseCategoryResponse(Guid Id, string Name, int CourseCount)
{
    public static CourseCategoryResponse From(CourseCategory category, int courseCount = 0) => new(category.Id, category.Name, courseCount);
}
