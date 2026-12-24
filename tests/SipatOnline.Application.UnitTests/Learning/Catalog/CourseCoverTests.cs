using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Catalog;

/// <summary>The picture of a training: kept only when it is what whoever sent it says it is.</summary>
public sealed class CourseCoverTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private readonly CatalogScene scene = new();

    [Fact]
    public async Task A_picture_is_kept_whole_with_its_line()
    {
        var course = scene.Course();

        var changed = await Set(course.Id, new CoverFile(new MemoryStream(Png), "image/png", Png.Length));

        Assert.Equal(("image/png", scene.Clock.GetUtcNow()), (changed.Value.CoverContentType, changed.Value.CoverUpdatedAt));
        Assert.Equal(Png, scene.Courses.Covers[course.Id].Data);
        Assert.Equal(["begin", "course:held", "course:cover", "audit:learning.platform_course.cover_set", "commit"], scene.Journal);
        Assert.Equal(CatalogErrors.CourseNotFound, (await Set(Guid.NewGuid(), new CoverFile(new MemoryStream(Png), "image/png", Png.Length))).Error);
    }

    [Theory]
    [InlineData("image/png", 12)]
    [InlineData("image/png", 10)]
    [InlineData("image/jpeg", 11)]
    [InlineData("text/html", 11)]
    public async Task One_of_another_size_or_type_than_it_says_is_refused(string type, long size)
    {
        var course = scene.Course();

        Assert.Equal(CatalogErrors.CoverContentInvalid, (await Set(course.Id, new CoverFile(new MemoryStream(Png), type, size))).Error);
        Assert.Empty(scene.Journal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData((2 * 1024 * 1024) + 1)]
    public async Task One_with_nothing_or_with_too_much_is_not_even_read(long size) =>
        Assert.Equal(CatalogErrors.CoverSizeInvalid, (await Set(scene.Course().Id, new CoverFile(Stream.Null, "image/png", size))).Error);

    [Fact]
    public async Task With_no_picture_it_says_so_and_who_may_not_change_it_is_told_that_first()
    {
        var company = new CatalogScene(Guid.NewGuid());

        Assert.Equal(CatalogErrors.CoverMissing, (await Set(scene.Course().Id, null)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await new SetCourseCover(company.Access, company.Courses, company.CourseChanges)
            .HandleAsync(new SetCourseCoverCommand(company.Course().Id, null), default)).Error);
    }

    [Fact]
    public async Task It_is_taken_off_and_then_there_is_none_to_show()
    {
        var course = scene.Course();
        await Set(course.Id, new CoverFile(new MemoryStream(Png), "image/png", Png.Length));
        var get = new GetCourseCover(scene.Access, scene.Courses);
        Assert.Equal(Png, (await get.HandleAsync(new GetCourseCoverQuery(course.Id), default)).Value.Data);

        var changed = await new RemoveCourseCover(scene.Access, scene.Courses, scene.CourseChanges)
            .HandleAsync(new RemoveCourseCoverCommand(course.Id), default);

        Assert.Null(changed.Value.CoverContentType);
        Assert.Equal(CatalogErrors.CoverNotFound, (await get.HandleAsync(new GetCourseCoverQuery(course.Id), default)).Error);
    }

    private Task<Result<PlatformCourse>> Set(Guid course, CoverFile? file) =>
        new SetCourseCover(scene.Access, scene.Courses, scene.CourseChanges).HandleAsync(new SetCourseCoverCommand(course, file), default);
}
