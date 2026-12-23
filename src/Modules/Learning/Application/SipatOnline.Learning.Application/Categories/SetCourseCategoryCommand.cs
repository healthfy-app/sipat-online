namespace SipatOnline.Learning.Application.Categories;

/// <param name="CategoryId">None takes the training out of the category it is in.</param>
public sealed record SetCourseCategoryCommand(Guid CourseId, Guid? CategoryId);
