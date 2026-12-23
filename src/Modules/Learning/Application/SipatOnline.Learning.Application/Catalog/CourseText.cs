using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The name and the description of a training, as they are kept.</summary>
public sealed record CourseText(string Title, string? Description)
{
    public static Result<CourseText> Clean(string? title, string? description)
    {
        if (CourseTitle.Of(title) is not { } kept) return CatalogErrors.TitleInvalid;
        var text = CourseDescription.Of(description);
        return CourseDescription.Fits(text) ? Result<CourseText>.Success(new CourseText(kept, text)) : CatalogErrors.DescriptionInvalid;
    }
}
