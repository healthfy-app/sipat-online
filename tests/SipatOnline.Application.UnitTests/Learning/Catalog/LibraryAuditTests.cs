using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Learning.Application.Catalog.Offered;
using SipatOnline.Learning.Application.Categories;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Pictures;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Catalog;

/// <summary>What the operation changes in its library leaves a line in the audit, in the same transaction; what is refused leaves none.</summary>
public sealed class LibraryAuditTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly CatalogScene scene = new();

    [Fact]
    public async Task A_category_and_the_trainings_in_it()
    {
        var food = new CourseCategory(Guid.NewGuid(), "Alimentação");
        var categories = new FakeCategories(food) { Journal = scene.Journal };
        var course = scene.Course();

        var made = await new CreateCourseCategory(scene.Access, categories, scene.Changes).HandleAsync(new CreateCourseCategoryCommand("Altura"), default);
        // the one that is there already is not made again
        await new CreateCourseCategory(scene.Access, categories, scene.Changes).HandleAsync(new CreateCourseCategoryCommand("altura"), default);
        await new RenameCourseCategory(scene.Access, categories, scene.Changes).HandleAsync(new RenameCourseCategoryCommand(food.Id, "Comida"), default);
        await new SetCourseCategory(scene.Access, scene.Courses, categories, scene.Courses, scene.Changes)
            .HandleAsync(new SetCourseCategoryCommand(course.Id, food.Id), default);
        Assert.Equal(
            [
                .. Turn("category:add", "learning.course_category.created"), "begin", "commit", .. Turn("category:rename", "learning.course_category.renamed"),
                .. Turn("course:category", "learning.platform_course.category_changed")
            ],
            scene.Journal);
        await new DeleteCourseCategory(scene.Access, categories, scene.Changes).HandleAsync(new DeleteCourseCategoryCommand(food.Id), default);
        await new DeleteCourseCategory(scene.Access, categories, scene.Changes).HandleAsync(new DeleteCourseCategoryCommand(food.Id), default);

        Assert.Equal(
            [
                ("learning.course_category.created", made.Value.Category.Id), ("learning.course_category.renamed", food.Id),
                ("learning.platform_course.category_changed", course.Id), ("learning.course_category.deleted", food.Id)
            ],
            Lines);
    }

    [Fact]
    public async Task An_assunto_and_the_videos_and_games_in_it()
    {
        var fire = new VideoSubject(Guid.NewGuid(), "Incêndio");
        var subjects = new FakeSubjects(fire) { Journal = scene.Journal };
        var (video, game) = (scene.Video(), scene.Game());

        var made = await new CreateSubject(scene.Access, subjects, scene.Changes).HandleAsync(new CreateSubjectCommand("Altura"), default);
        await new SetGameSubjects(scene.Access, scene.Games, subjects, subjects, scene.Changes)
            .HandleAsync(new SetGameSubjectsCommand(game.Id, [fire.Id]), default);
        await new ChangeVideosSubjects(scene.Access, subjects, subjects, scene.Changes)
            .HandleAsync(new ChangeVideosSubjectsCommand([video.Id], [fire.Id], null), default);
        await new DeleteSubject(scene.Access, subjects, scene.Changes).HandleAsync(new DeleteSubjectCommand(fire.Id), default);

        Assert.Equal(
            [
                ("learning.video_subject.created", made.Value.Subject.Id), ("learning.game_module.subjects_changed", game.Id),
                ("learning.platform_course.video_subjects_changed", video.Id), ("learning.video_subject.deleted", fire.Id)
            ],
            Lines);
        Assert.Equal(
            [
                .. Turn("subject:add", "learning.video_subject.created"), .. Turn("game:subjects", "learning.game_module.subjects_changed"),
                .. Turn("video:subjects", "learning.platform_course.video_subjects_changed"), .. Turn("subject:delete", "learning.video_subject.deleted")
            ],
            scene.Journal);
    }

    [Fact]
    public async Task Many_videos_at_once_leave_a_line_for_each_one_that_changed_with_what_came_in_and_what_left()
    {
        var (fire, height) = (new VideoSubject(Guid.NewGuid(), "Incêndio"), new VideoSubject(Guid.NewGuid(), "Altura"));
        var subjects = new FakeSubjects(fire, height);
        var (one, other, same) = (scene.Video(), scene.Video(), scene.Video());
        subjects.OfVideos.UnionWith([(one.Id, height.Id), (same.Id, fire.Id)]);

        await new ChangeVideosSubjects(scene.Access, subjects, subjects, scene.Changes)
            .HandleAsync(new ChangeVideosSubjectsCommand([one.Id, other.Id, same.Id], [fire.Id], [height.Id]), default);

        Assert.Equal([one.Id, other.Id], Lines.Select(line => line.Subject));
        Assert.Equal([$"+{fire.Id} -{height.Id}", $"+{fire.Id}"], scene.Audit.Records.Select(line => line.Detail));
    }

    [Fact]
    public async Task Many_videos_that_were_already_as_asked_leave_no_line()
    {
        var fire = new VideoSubject(Guid.NewGuid(), "Incêndio");
        var subjects = new FakeSubjects(fire);
        var change = new ChangeVideosSubjects(scene.Access, subjects, subjects, scene.Changes);

        Assert.True((await change.HandleAsync(new ChangeVideosSubjectsCommand([scene.Video().Id], null, [fire.Id]), default)).IsSuccess);

        Assert.Empty(scene.Audit.Records);
    }

    [Fact]
    public async Task A_video_a_picture_and_a_ready_sipat()
    {
        var (video, model) = (scene.Video(), scene.Course());
        var pictures = new FakeVideoPictures(scene.Journal);
        var videos = new ChangeableVideos(scene.Access, scene.Library, scene.Changes);

        await new RenameVideo(videos, scene.Library).HandleAsync(new RenameVideoCommand(video.Id, "Altura"), default);
        await new RenameVideo(videos, scene.Library).HandleAsync(new RenameVideoCommand(video.Id, " "), default);
        await new SetVideoPicture(videos, pictures, scene.Clock).HandleAsync(new SetVideoPictureCommand(video.Id, Png), default);
        await new RemoveVideoPicture(videos, pictures).HandleAsync(new RemoveVideoPictureCommand(video.Id), default);
        var image = await new AddGameImage(scene.Access, scene.Games, scene.Changes).HandleAsync(new AddGameImageCommand(Png), default);
        var offer = new OfferReadySipat(scene.Access, scene.Courses, scene.Courses, scene.Changes);
        await offer.HandleAsync(new OfferReadySipatCommand(model.Id, true), default);
        await offer.HandleAsync(new OfferReadySipatCommand(model.Id, false), default);

        Assert.Equal(
            [
                ("learning.platform_course.video_renamed", video.Id), ("learning.platform_course.video_picture_set", video.Id),
                ("learning.platform_course.video_picture_removed", video.Id), ("learning.game_image.added", image.Value.Id),
                ("learning.platform_course.ready_sipat_on", model.Id), ("learning.platform_course.ready_sipat_off", model.Id)
            ],
            Lines);
        Assert.Equal(
            [
                .. Turn("library:rename", "learning.platform_course.video_renamed"), .. Turn("video:picture", "learning.platform_course.video_picture_set"),
                .. Turn("video:no-picture", "learning.platform_course.video_picture_removed"), .. Turn("image:add", "learning.game_image.added"),
                .. Turn("course:ready", "learning.platform_course.ready_sipat_on"), .. Turn("course:ready", "learning.platform_course.ready_sipat_off")
            ],
            scene.Journal);
    }

    private IEnumerable<(string Action, Guid Subject)> Lines => scene.Audit.Records.Select(line => (line.Action, Guid.Parse(line.SubjectId)));

    /// <summary>One change from beginning to end: what was saved, and then its line, before the commit that keeps both.</summary>
    private static string[] Turn(string saved, string line) => ["begin", saved, "audit:" + line, "commit"];
}
