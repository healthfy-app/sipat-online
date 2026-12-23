using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Categories;

/// <summary>The refusals of the categories of the library, and of putting a training in one.</summary>
public static class CategoryErrors
{
    public static DomainError NameRequired { get; } = new("learning.category.invalid", "Informe o nome da categoria.");

    public static DomainError NameTaken { get; } = new("learning.category.invalid", "Já existe uma categoria com esse nome.");

    /// <summary>The category chosen for a training is not there.</summary>
    public static DomainError Unknown { get; } = new("learning.category.invalid", "A categoria escolhida não existe.");

    /// <summary>The category to change is already gone.</summary>
    public static DomainError NotFound { get; } = new("learning.category.not_found", "A categoria não foi encontrada.", ErrorKind.NotFound);
}
