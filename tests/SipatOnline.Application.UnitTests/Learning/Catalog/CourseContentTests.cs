using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Catalog;

/// <summary>What a training holds: its lessons, its videos, and which ones it may not have.</summary>
public sealed class CourseContentTests
{
    private readonly CatalogScene scene = new();

    [Fact]
    public async Task Lessons_are_kept_trimmed_and_a_video_with_no_name_of_its_own_keeps_the_librarys()
    {
        var (named, plain) = (scene.Video(), scene.Video());
        var course = scene.Course();

        var changed = await Structure(course.Id, new CourseLessonDraft(null, " Aula 1 ", " ",
            [new CourseLessonVideoDraft(named.Id, " Escadas "), new CourseLessonVideoDraft(plain.Id, " ")]));

        Assert.Equal([named, plain], changed.Value.Videos);
        var grid = scene.Grids.Kept[course.Id];
        Assert.Equal(("Aula 1", null), (Assert.Single(grid.Lessons).Title, grid.Lessons[0].Description));
        Assert.Equal([new PlacedVideo(named.Id, grid.Lessons[0].Id, "Escadas"), new PlacedVideo(plain.Id, grid.Lessons[0].Id)], grid.Videos);
        Assert.Equal(["begin", "course:held", "course:grid", "audit:learning.platform_course.structure_changed", "commit"], scene.Journal);
    }

    [Fact]
    public async Task A_lesson_the_training_has_keeps_its_day_and_one_it_does_not_know_is_new()
    {
        var course = scene.Course();
        GridLesson monday = new(Guid.NewGuid(), "Segunda", "Texto", new DateOnly(2027, 3, 1), "EPI");
        scene.Grids.Kept[course.Id] = new TrainingGrid([monday], [], []);
        var unknown = Guid.NewGuid();

        await Structure(course.Id, new(unknown, "Terça", null, []), new(monday.Id, "Segunda-feira", null, []));

        var lessons = scene.Grids.Kept[course.Id].Lessons;
        Assert.Equal(monday with { Title = "Segunda-feira", Description = null }, lessons[1]);
        Assert.Equal(("Terça", null), (lessons[0].Title, lessons[0].Date));
        Assert.NotEqual(unknown, lessons[0].Id);
    }

    [Fact]
    public void A_training_has_up_to_a_hundred_lessons_each_with_a_name_and_texts_that_fit()
    {
        CourseLessonDraft Lesson(string title, string? description = null, params CourseLessonVideoDraft[] videos) => new(null, title, description, videos);
        var tooLong = new string('a', 201);

        Assert.Equal(CatalogErrors.LessonsInvalid, LessonRules.Clean(null).Error);
        Assert.Equal(CatalogErrors.LessonsInvalid, LessonRules.Clean([.. Enumerable.Repeat(Lesson("Aula"), 101)]).Error);
        Assert.Equal(CatalogErrors.LessonInvalid, LessonRules.Clean([Lesson(" ")]).Error);
        Assert.Equal(CatalogErrors.LessonInvalid, LessonRules.Clean([Lesson(tooLong)]).Error);
        Assert.Equal(CatalogErrors.LessonInvalid, LessonRules.Clean([Lesson("Aula", new string('a', 2001))]).Error);
        Assert.Equal(CatalogErrors.LessonVideoTitleInvalid,
            LessonRules.Clean([Lesson("Aula", null, new CourseLessonVideoDraft(Guid.NewGuid(), tooLong))]).Error);
        Assert.Empty(LessonRules.Clean([]).Value);
    }

    [Fact]
    public async Task A_training_holds_each_video_once_whatever_the_lesson()
    {
        var video = scene.Video();
        var course = scene.Course();

        Assert.Equal(CatalogErrors.VideosRepeated, (await Videos(course.Id, video.Id, video.Id)).Error);
        Assert.Equal(CatalogErrors.VideosRepeated, (await Structure(course.Id, Holding("Aula 1", video), Holding("Aula 2", video))).Error);
        Assert.Equal(CatalogErrors.VideosRepeated,
            (await new SetCourseVideos(scene.Access, scene.VideoRules, scene.CourseChanges)
                .HandleAsync(new SetCourseVideosCommand(course.Id, null), default)).Error);
    }

    [Fact]
    public async Task One_already_published_keeps_at_least_one_video()
    {
        var published = scene.Course(PlatformCourseStatus.Published, null, scene.Video());
        var draft = scene.Course(PlatformCourseStatus.Draft, null, scene.Video());

        Assert.Equal(CatalogErrors.PublishedRequiresVideo, (await Videos(published.Id)).Error);
        Assert.Empty((await Videos(draft.Id)).Value.Videos);
        Assert.Equal(CatalogErrors.CourseNotFound, (await Videos(Guid.NewGuid())).Error);
    }

    [Fact]
    public async Task One_published_by_somebody_else_a_moment_ago_keeps_its_last_video()
    {
        var course = scene.Course(PlatformCourseStatus.Draft, null, scene.Video());
        void Publish() => scene.Courses.Kept[course.Id] = scene.Courses.Kept[course.Id] with { Status = PlatformCourseStatus.Published };

        scene.Grids.WhileWaiting = Publish;
        Assert.Equal(CatalogErrors.PublishedRequiresVideo, (await Structure(course.Id)).Error);

        scene.Courses.Kept[course.Id] = course;
        scene.Grids.WhileWaiting = Publish;
        Assert.Equal(CatalogErrors.PublishedRequiresVideo, (await Videos(course.Id)).Error);
        Assert.Single(scene.Grids.Kept[course.Id].Videos);
    }

    [Fact]
    public async Task A_video_still_converting_only_stays_where_it_already_was()
    {
        var converting = scene.Video("Resgate", PlatformVideoStatus.Processing);
        var (its, another) = (scene.Course(PlatformCourseStatus.Draft, null, converting), scene.Course());

        Assert.True((await Videos(its.Id, converting.Id)).IsSuccess);
        Assert.Equal(CatalogErrors.VideoNotReady("Resgate"), (await Videos(another.Id, converting.Id)).Error);
    }

    [Fact]
    public async Task A_video_that_is_not_there_changes_nothing()
    {
        var course = scene.Course();

        Assert.Equal(CatalogErrors.ListedVideoNotFound, (await Videos(course.Id, Guid.NewGuid())).Error);
        Assert.Equal(["begin", "course:held"], scene.Journal);
    }

    [Fact]
    public async Task A_company_changes_the_lessons_only_of_the_training_it_was_let_in_to_and_never_the_plain_list()
    {
        var company = new CatalogScene(Guid.NewGuid());
        var (its, another) = (company.Course(), company.Course());
        company.Grant.Grant(CatalogPermission.TrainingGrid, its.Id);
        var set = new SetCourseStructure(company.Access, company.VideoRules, company.CourseChanges);

        Assert.True((await set.HandleAsync(new SetCourseStructureCommand(its.Id, []), default)).IsSuccess);
        Assert.Equal(CatalogErrors.Forbidden, (await set.HandleAsync(new SetCourseStructureCommand(another.Id, []), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden,
            (await new SetCourseVideos(company.Access, company.VideoRules, company.CourseChanges)
                .HandleAsync(new SetCourseVideosCommand(its.Id, []), default)).Error);
    }

    private static CourseLessonDraft Holding(string title, PlatformCourseVideo video) =>
        new(null, title, null, [new CourseLessonVideoDraft(video.Id, null)]);

    private Task<Result<PlatformCourse>> Structure(Guid course, params CourseLessonDraft[] lessons) =>
        new SetCourseStructure(scene.Access, scene.VideoRules, scene.CourseChanges)
            .HandleAsync(new SetCourseStructureCommand(course, lessons), default);

    private Task<Result<PlatformCourse>> Videos(Guid course, params Guid[] videoIds) =>
        new SetCourseVideos(scene.Access, scene.VideoRules, scene.CourseChanges)
            .HandleAsync(new SetCourseVideosCommand(course, videoIds), default);
}
