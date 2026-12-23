using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>A category and how many trainings are in it.</summary>
public sealed record CountedCategory(CourseCategory Category, int CourseCount);
