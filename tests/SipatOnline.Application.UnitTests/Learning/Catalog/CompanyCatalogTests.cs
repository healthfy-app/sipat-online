using SipatOnline.Application.UnitTests.Learning.CompanyTrainings;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Application.Catalog.Offered;
using SipatOnline.Learning.Application.CompanyGames;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Catalog;

/// <summary>The catalog as a company chooses from it.</summary>
public sealed class CompanyCatalogTests
{
    private readonly CompanyTrainingScene scene = new();

    [Fact]
    public async Task It_has_what_the_plan_lets_the_company_use_and_how_it_is_sorted()
    {
        var at = scene.Catalog;
        var (hiddenVideo, game) = (at.Video(), at.Game());
        at.Game(company: Guid.NewGuid());
        var (full, empty) = (at.Course(PlatformCourseStatus.Published, null, scene.Video), at.Course(PlatformCourseStatus.Published));
        var reads = new FakeReads([full, empty], [new PlatformLibraryVideo(scene.Video, 1)]);
        var (category, subject) = (new CourseCategory(Guid.NewGuid(), "Postura"), new VideoSubject(Guid.NewGuid(), "Incêndio"));
        var subjects = new FakeSubjects(subject);
        subjects.OfVideos.Add((scene.Video.Id, subject.Id));
        subjects.OfVideos.Add((hiddenVideo.Id, subject.Id));
        var plan = new FakeProgramPlan(hiddenVideo.Id);

        var catalog = (await new GetCompanyCatalog(plan, new BlockedVideos(plan, new FakeProgramQueries(), at.Tenant), reads,
                new CompanyGameLibrary(at.Access, plan, new FakeCompanyReach(CompanyReach.Administrator), at.Games),
                new CatalogLabelReading(new FakeCategories(category), subjects, subjects))
            .HandleAsync(new CompanyCatalogQuery(), default)).Value;

        Assert.Equal([full], catalog.Themes);
        Assert.Equal(scene.Video, Assert.Single(catalog.Videos).Video);
        Assert.Equal([hiddenVideo.Id], reads.Except);
        Assert.Equal(game, Assert.Single(catalog.Games).Module);
        Assert.Equal([category], catalog.Labels.Categories);
        Assert.Equal([subject], catalog.Labels.Subjects);
        Assert.Equal([(scene.Video.Id, subject.Id)], catalog.Labels.VideoSubjects.SelectMany(video => video.SubjectIds, (video, id) => (video.VideoId, id)));
    }

    [Fact]
    public async Task The_picture_of_a_training_is_of_who_sees_it_and_a_models_is_of_everyone()
    {
        var at = scene.Catalog;
        var (model, unseen) = (at.Course(), at.Course(company: scene.Company));
        scene.Trainings.Unseen.Add(unseen.Id);
        foreach (var course in new[] { model, unseen, scene.Course }) at.Courses.Covers[course.Id] = new PlatformCourseCover("image/png", [1]);
        async Task<Result<PlatformCourseCover>> Cover(CatalogScene asking, Guid course) =>
            await new GetCompanyCatalogCover(asking.Access, scene.Trainings, at.Courses).HandleAsync(new CompanyCatalogCoverQuery(course), default);

        Assert.True((await Cover(at, model.Id)).IsSuccess);
        Assert.True((await Cover(at, scene.Course.Id)).IsSuccess);
        Assert.Equal(CatalogErrors.CoverNotFound, (await Cover(at, unseen.Id)).Error);
        Assert.Equal(CatalogErrors.CoverNotFound, (await Cover(at, at.Course().Id)).Error);
        Assert.Equal(CatalogErrors.CoverNotFound, (await Cover(new CatalogScene(Guid.NewGuid()), scene.Course.Id)).Error);
        Assert.Equal(CatalogErrors.CoverNotFound, (await Cover(new CatalogScene(), scene.Course.Id)).Error);
    }

    /// <summary>What the database gives back, and the videos it was told to leave out.</summary>
    private sealed class FakeReads(PlatformCourse[] subjects, PlatformLibraryVideo[] videos) : ICompanyCatalogReads
    {
        public IReadOnlySet<Guid> Except { get; private set; } = new HashSet<Guid>();

        public Task<IReadOnlyList<PlatformCourse>> PublishedSubjectsAsync(IReadOnlySet<Guid> except, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PlatformCourse>>(subjects);

        public Task<IReadOnlyList<PlatformLibraryVideo>> LibraryAsync(IReadOnlySet<Guid> except, CancellationToken cancellationToken)
        {
            Except = except;
            return Task.FromResult<IReadOnlyList<PlatformLibraryVideo>>(videos);
        }
    }
}
