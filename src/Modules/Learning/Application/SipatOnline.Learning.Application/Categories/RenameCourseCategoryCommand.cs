namespace SipatOnline.Learning.Application.Categories;

public sealed record RenameCourseCategoryCommand(Guid CategoryId, string? Name);
