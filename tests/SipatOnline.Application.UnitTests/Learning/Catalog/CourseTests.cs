using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Application.Catalog.Offered;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.Catalog;

/// <summary>The trainings of the catalog: who makes, changes, copies and deletes them, and in which order a refusal is said.</summary>
public sealed class CourseTests
{
    private readonly CatalogScene scene = new();

    [Fact]
    public async Task A_training_starts_as_an_empty_draft_and_leaves_its_line()
    {
        var created = await Create(scene).HandleAsync(new CreateCourseCommand(" Altura ", "  ", true), default);

        Assert.Equal(("Altura", null, PlatformCourseStatus.Draft, true),
            (created.Value.Title, created.Value.Description, created.Value.Status, created.Value.GamificationEnabled));
        Assert.Equal(["begin", "course:add", "audit:learning.platform_course.created", "commit"], scene.Journal);
        var line = Assert.Single(scene.Audit.Records);
        Assert.Equal((scene.Actor.UserId, null, "platform_course", created.Value.Id.ToString("D")),
            (line.ActorId, line.TenantId, line.SubjectType, line.SubjectId));
    }

    [Fact]
    public async Task A_training_needs_a_name_and_a_description_that_fits()
    {
        Assert.Equal(CourseErrors.TitleInvalid, (await Create(scene).HandleAsync(new CreateCourseCommand(" ", null, false), default)).Error);
        Assert.Equal(CourseErrors.DescriptionInvalid,
            (await Create(scene).HandleAsync(new CreateCourseCommand("Altura", new string('a', 2001), false), default)).Error);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task The_catalog_is_the_operations()
    {
        var company = new CatalogScene(Guid.NewGuid());
        var course = company.Course();

        Assert.Equal(CatalogErrors.Forbidden, (await new ListCourses(company.Access, company.Courses).HandleAsync(new ListCoursesQuery(), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await Create(company).HandleAsync(new CreateCourseCommand("Altura", null, false), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await Update(company).HandleAsync(Details(course.Id), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await Duplicate(company).HandleAsync(new DuplicateCourseCommand(course.Id), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await Delete(company).HandleAsync(new DeleteCourseCommand(course.Id), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await Offer(company).HandleAsync(new OfferReadySipatCommand(course.Id, true), default)).Error);
        Assert.Empty(company.Journal);
    }

    [Fact]
    public async Task A_company_changes_only_the_training_it_was_let_in_to()
    {
        var company = new CatalogScene(Guid.NewGuid());
        var (its, another) = (company.Course(), company.Course());
        company.Grant.Grant(CatalogPermission.TrainingDetails, its.Id);

        Assert.True((await Update(company).HandleAsync(Details(its.Id), default)).IsSuccess);
        Assert.Equal(CatalogErrors.Forbidden, (await Update(company).HandleAsync(Details(another.Id), default)).Error);
    }

    [Fact]
    public async Task What_is_wrong_in_the_details_is_said_one_thing_at_a_time()
    {
        var course = scene.Course();
        async Task<DomainError> Refused(UpdateCourseDetailsCommand command) => (await Update(scene).HandleAsync(command, default)).Error;

        Assert.Equal(CatalogErrors.StatusInvalid, await Refused(new(course.Id, " ", null, null, true, "Xadrez")));
        Assert.Equal(GameErrors.TypeInvalid, await Refused(new(course.Id, " ", null, PlatformCourseStatus.Draft, true, "Xadrez")));
        Assert.Equal(CourseErrors.TitleInvalid, await Refused(new(Guid.NewGuid(), " ", null, PlatformCourseStatus.Draft, true)));
        Assert.Equal(CatalogErrors.CourseNotFound, await Refused(new(Guid.NewGuid(), "Altura", null, PlatformCourseStatus.Published, true)));
        Assert.Equal(CatalogErrors.PublishRequiresVideo, await Refused(new(course.Id, "Altura", null, PlatformCourseStatus.Published, true)));
        Assert.DoesNotContain("commit", scene.Journal);
    }

    [Fact]
    public async Task One_emptied_by_somebody_else_a_moment_ago_is_not_published()
    {
        var course = scene.Course(PlatformCourseStatus.Draft, null, scene.Video());
        scene.Grids.WhileWaiting = () => scene.Grids.Kept[course.Id] = TrainingGrid.Empty;

        var published = await Update(scene).HandleAsync(new(course.Id, "Altura", null, PlatformCourseStatus.Published, true), default);

        Assert.Equal(CatalogErrors.PublishRequiresVideo, published.Error);
        Assert.Equal(PlatformCourseStatus.Draft, scene.Courses.Kept[course.Id].Status);
    }

    [Fact]
    public async Task The_companys_training_takes_the_new_name_in_the_same_transaction()
    {
        var course = scene.Course(PlatformCourseStatus.Published, Guid.NewGuid(), scene.Video());

        var changed = await Update(scene).HandleAsync(
            new UpdateCourseDetailsCommand(course.Id, " Altura e escadas ", "Texto", PlatformCourseStatus.Published, false, "memory"), default);

        Assert.Equal(("Altura e escadas", "Texto", false, GamificationGameType.Memory),
            (changed.Value.Title, changed.Value.Description, changed.Value.GamificationEnabled, changed.Value.GameType));
        Assert.Equal("Altura e escadas", scene.Courses.Followed[course.Id]);
        Assert.Equal(["begin", "course:held", "training:title", "course:update", "audit:learning.platform_course.updated", "commit"], scene.Journal);
    }

    [Fact]
    public async Task Saving_the_details_it_already_has_leaves_no_line()
    {
        var course = scene.Course();

        var saved = await Update(scene).HandleAsync(
            new UpdateCourseDetailsCommand(course.Id, course.Title, course.Description, course.Status, course.GamificationEnabled), default);

        Assert.True(saved.IsSuccess);
        Assert.Empty(scene.Audit.Records);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public async Task A_kind_of_game_that_is_not_said_stays_as_it_was(string? said)
    {
        var course = scene.Course();
        scene.Courses.Kept[course.Id] = course with { GameType = GamificationGameType.Ordering };

        var changed = await Update(scene).HandleAsync(
            new UpdateCourseDetailsCommand(course.Id, "Altura", null, PlatformCourseStatus.Draft, true, said), default);

        Assert.Equal(GamificationGameType.Ordering, changed.Value.GameType);
    }

    [Fact]
    public async Task A_copy_is_a_draft_with_everything_the_source_holds_and_says_it_is_a_copy()
    {
        var video = scene.Video();
        var source = scene.Course(PlatformCourseStatus.Published, null, video);
        scene.Grids.Kept[source.Id] = scene.Grids.Kept[source.Id].WithGames([new CourseModulePlacement(Guid.NewGuid(), 1)]);
        scene.Stops.Of(source.Id)[video.Id] = [new VideoCheckpoint(5, Guid.NewGuid())];
        scene.Courses.Covers[source.Id] = new PlatformCourseCover("image/png", [1]);

        var copy = await Duplicate(scene).HandleAsync(new DuplicateCourseCommand(source.Id), default);

        Assert.NotEqual(source.Id, copy.Value.Id);
        Assert.Equal(("Altura (cópia)", PlatformCourseStatus.Draft), (copy.Value.Title, copy.Value.Status));
        Assert.Equal(source.Videos, copy.Value.Videos);
        Assert.Equal(scene.Grids.Kept[source.Id].Games, scene.Grids.Kept[copy.Value.Id].Games);
        Assert.Equal(scene.Stops.Of(source.Id), scene.Stops.Of(copy.Value.Id));
        Assert.Same(scene.Courses.Covers[source.Id], scene.Courses.Covers[copy.Value.Id]);
        Assert.Equal(["begin", "course:add", "course:grid", "course:stops", "course:cover", "audit:learning.platform_course.duplicated", "commit"], scene.Journal);
        Assert.Equal(copy.Value.Id.ToString("D"), Assert.Single(scene.Audit.Records).SubjectId);
        Assert.Equal(CatalogErrors.CourseNotFound, (await Duplicate(scene).HandleAsync(new DuplicateCourseCommand(Guid.NewGuid()), default)).Error);
    }

    [Fact]
    public async Task A_companys_training_is_neither_deleted_nor_offered_nor_copied_from_the_catalog()
    {
        var training = scene.Course(company: Guid.NewGuid());

        Assert.Equal(CatalogErrors.OfACompany, (await Delete(scene).HandleAsync(new DeleteCourseCommand(training.Id), default)).Error);
        Assert.Equal(CatalogErrors.OnlyAModelIsOffered, (await Offer(scene).HandleAsync(new OfferReadySipatCommand(training.Id, true), default)).Error);
        Assert.Equal(CatalogErrors.OnlyAModelIsCopied, (await Duplicate(scene).HandleAsync(new DuplicateCourseCommand(training.Id), default)).Error);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task A_model_leaves_with_its_line_and_one_that_is_gone_changes_nothing()
    {
        var model = scene.Course();

        Assert.True((await Delete(scene).HandleAsync(new DeleteCourseCommand(model.Id), default)).IsSuccess);
        Assert.Equal(["begin", "course:delete", "audit:learning.platform_course.deleted", "commit"], scene.Journal);

        scene.Journal.Clear();
        Assert.Equal(CatalogErrors.CourseNotFound, (await Delete(scene).HandleAsync(new DeleteCourseCommand(model.Id), default)).Error);
        Assert.Equal(["begin", "course:delete"], scene.Journal);
    }

    [Fact]
    public async Task A_model_is_offered_whole_and_stops_being()
    {
        var model = scene.Course();

        Assert.True((await Offer(scene).HandleAsync(new OfferReadySipatCommand(model.Id, true), default)).IsSuccess);
        Assert.True(scene.Courses.Kept[model.Id].IsReadySipat);
        Assert.True((await Offer(scene).HandleAsync(new OfferReadySipatCommand(model.Id, false), default)).IsSuccess);
        Assert.False(scene.Courses.Kept[model.Id].IsReadySipat);
        Assert.Equal(CatalogErrors.CourseNotFound, (await Offer(scene).HandleAsync(new OfferReadySipatCommand(Guid.NewGuid(), true), default)).Error);
    }

    private static UpdateCourseDetailsCommand Details(Guid course) => new(course, "Escadas", null, PlatformCourseStatus.Draft, true);

    private static CreateCourse Create(CatalogScene scene) => new(scene.Access, scene.Courses, scene.Changes);

    private static UpdateCourseDetails Update(CatalogScene scene) => new(scene.Access, scene.DetailsChange);

    private static DuplicateCourse Duplicate(CatalogScene scene) =>
        new(scene.Access, scene.Courses, new CourseCopying(scene.Courses, scene.Grids, scene.Stops, scene.Courses), scene.Changes);

    private static DeleteCourse Delete(CatalogScene scene) => new(scene.Access, scene.Courses, scene.Courses, scene.Changes);

    private static OfferReadySipat Offer(CatalogScene scene) => new(scene.Access, scene.Courses, scene.Courses, scene.Changes);
}
