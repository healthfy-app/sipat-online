using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Categories;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Categories;

/// <summary>The categories of the library, and the one a training is in.</summary>
public sealed class CategoryTests
{
    private static readonly CourseCategory Food = new(Guid.NewGuid(), "Alimentação");
    private static readonly CourseCategory Posture = new(Guid.NewGuid(), "Postura");

    private readonly CatalogScene scene = new();
    private readonly FakeCategories categories = new(Food, Posture);

    [Fact]
    public async Task Each_says_how_many_trainings_are_in_it()
    {
        categories.Counts[Food.Id] = 4;

        var listed = await new ListCourseCategories(scene.Access, categories).HandleAsync(new ListCourseCategoriesQuery(), default);

        Assert.Equal([new CountedCategory(Food, 4), new CountedCategory(Posture, 0)], listed.Value);
    }

    [Fact]
    public async Task A_name_already_there_gives_back_that_one()
    {
        var create = new CreateCourseCategory(scene.Access, categories, scene.Changes);

        var again = await create.HandleAsync(new CreateCourseCategoryCommand(" POSTURA "), default);
        var cut = await create.HandleAsync(new CreateCourseCategoryCommand(new string('a', 90)), default);

        Assert.Equal((Posture, false), (again.Value.Category, again.Value.IsNew));
        Assert.Equal((80, true), (cut.Value.Category.Name.Length, cut.Value.IsNew));
        Assert.Equal(CategoryErrors.NameRequired, (await create.HandleAsync(new CreateCourseCategoryCommand(" "), default)).Error);
    }

    [Fact]
    public async Task Another_name_is_one_no_other_category_has()
    {
        var rename = new RenameCourseCategory(scene.Access, categories, scene.Changes);
        async Task<Result<Done>> Named(Guid category, string? name) => await rename.HandleAsync(new RenameCourseCategoryCommand(category, name), default);

        // its own name, spelled another way, is no other's
        Assert.True((await Named(Food.Id, "ALIMENTAÇÃO")).IsSuccess);
        Assert.Equal(CategoryErrors.NameTaken, (await Named(Food.Id, "postura")).Error);
        Assert.Equal(CategoryErrors.NameRequired, (await Named(Guid.NewGuid(), " ")).Error);
        Assert.Equal(CategoryErrors.NotFound, (await Named(Guid.NewGuid(), "postura")).Error);
        Assert.Equal(["ALIMENTAÇÃO", "Postura"], categories.Kept.Select(category => category.Name));
    }

    [Fact]
    public async Task A_training_goes_into_a_category_there_is_or_into_none()
    {
        var course = scene.Course();
        var set = new SetCourseCategory(scene.Access, scene.Courses, categories, scene.Courses, scene.Changes);

        Assert.True((await set.HandleAsync(new SetCourseCategoryCommand(course.Id, Food.Id), default)).IsSuccess);
        Assert.Equal(Food.Id, scene.Courses.Kept[course.Id].CategoryId);
        Assert.True((await set.HandleAsync(new SetCourseCategoryCommand(course.Id, null), default)).IsSuccess);
        Assert.Null(scene.Courses.Kept[course.Id].CategoryId);

        Assert.Equal(CategoryErrors.Unknown, (await set.HandleAsync(new SetCourseCategoryCommand(course.Id, Guid.NewGuid()), default)).Error);
        Assert.Equal(CatalogErrors.CourseNotFound, (await set.HandleAsync(new SetCourseCategoryCommand(Guid.NewGuid(), Guid.NewGuid()), default)).Error);
    }

    [Fact]
    public async Task They_are_the_operations_and_one_that_is_gone_is_not_deleted_twice()
    {
        var access = new CatalogScene(Guid.NewGuid()).Access;
        Assert.Equal(CatalogErrors.Forbidden, (await new ListCourseCategories(access, categories).HandleAsync(new ListCourseCategoriesQuery(), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await new CreateCourseCategory(access, categories, scene.Changes).HandleAsync(new CreateCourseCategoryCommand("Altura"), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await new RenameCourseCategory(access, categories, scene.Changes).HandleAsync(new RenameCourseCategoryCommand(Food.Id, "Altura"), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await new DeleteCourseCategory(access, categories, scene.Changes).HandleAsync(new DeleteCourseCategoryCommand(Food.Id), default)).Error);

        var delete = new DeleteCourseCategory(scene.Access, categories, scene.Changes);
        Assert.True((await delete.HandleAsync(new DeleteCourseCategoryCommand(Food.Id), default)).IsSuccess);
        Assert.Equal(CategoryErrors.NotFound, (await delete.HandleAsync(new DeleteCourseCategoryCommand(Food.Id), default)).Error);
    }
}
