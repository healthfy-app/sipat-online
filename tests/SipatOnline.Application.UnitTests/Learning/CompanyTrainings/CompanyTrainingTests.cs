using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyGames;
using SipatOnline.Learning.Application.CompanyTrainings;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.CompanyTrainings;

/// <summary>What the video editor does with a company's training, once the door let it in.</summary>
public sealed class CompanyTrainingTests
{
    private readonly CompanyTrainingScene scene = new();

    [Fact]
    public async Task It_opens_with_the_videos_the_company_can_no_longer_use()
    {
        scene.Kept.Add(scene.Video.Id);
        scene.Kept.Add(Guid.NewGuid());

        var opened = await Open().HandleAsync(new CompanyTrainingQuery(scene.Course.Id), default);

        Assert.Equal((scene.Course, scene.Training), (opened.Value.Course, opened.Value.Open.Training));
        Assert.Equal([scene.Video.Id], opened.Value.UnavailableVideoIds);
    }

    [Fact]
    public async Task It_opens_from_the_training_too_and_from_no_company_there_is_none()
    {
        GetCompanyTrainingOfSipat From(Guid? company) => new(new FakeTenantContext(company), scene.Trainings, Open());
        var query = new CompanyTrainingOfSipatQuery(scene.Training.Id);

        Assert.Equal(scene.Course, (await From(scene.Company).HandleAsync(query, default)).Value.Course);
        Assert.Equal(ProgramErrors.NotFound, (await From(null).HandleAsync(query, default)).Error);
        Assert.Equal(ProgramErrors.NotFound, (await From(Guid.NewGuid()).HandleAsync(query, default)).Error);
        Assert.Equal(ProgramErrors.NotFound, (await From(scene.Company).HandleAsync(new CompanyTrainingOfSipatQuery(scene.Course.Id), default)).Error);
    }

    [Fact]
    public async Task The_company_writes_the_name_and_the_description_and_the_rest_stays()
    {
        scene.Catalog.Courses.Kept[scene.Course.Id] = scene.Course with { GamificationEnabled = true, GameType = GamificationGameType.Memory };
        var update = new UpdateCompanyTraining(scene.Door, scene.Catalog.Courses,
            new UpdateCourseDetails(scene.Catalog.Access, scene.Catalog.Courses, scene.Catalog.Courses, scene.Catalog.Courses, scene.Catalog.Changes));

        var changed = await update.HandleAsync(new UpdateCompanyTrainingCommand(scene.Course.Id, "SIPAT 2027", "Texto"), default);

        Assert.Equal(("SIPAT 2027", "Texto", PlatformCourseStatus.Published, true, GamificationGameType.Memory),
            (changed.Value.Title, changed.Value.Description, changed.Value.Status, changed.Value.GamificationEnabled, changed.Value.GameType));
        Assert.Equal("SIPAT 2027", scene.Catalog.Courses.Followed[scene.Course.Id]);
    }

    [Fact]
    public async Task A_video_new_in_the_training_brings_its_games_in_the_same_transaction()
    {
        var added = scene.Catalog.Video("Escadas");
        var models = new FakeCheckpointModels(scene.Catalog.Journal, scene.Video.Id);

        var changed = await Structure(models, scene.Video.Id, added.Id);

        Assert.Equal([scene.Video, added], changed.Value.Videos);
        Assert.Equal([added.Id], models.Brought);
        // the inner transaction joins the outer one, which commits last
        Assert.Equal(["begin", "begin", "course:videos", "audit:learning.platform_course.structure_changed", "commit", "games:brought", "commit"],
            scene.Catalog.Journal);
    }

    [Fact]
    public async Task With_nothing_new_nothing_is_brought_and_a_refused_change_commits_nothing()
    {
        var models = new FakeCheckpointModels(scene.Catalog.Journal, scene.Video.Id);

        Assert.True((await Structure(models, scene.Video.Id)).IsSuccess);
        Assert.Empty(models.Brought);

        scene.Catalog.Journal.Clear();
        Assert.Equal(CatalogErrors.PublishedRequiresVideo, (await Structure(models)).Error);
        Assert.Equal(["begin"], scene.Catalog.Journal);
    }

    [Fact]
    public async Task A_video_the_company_cannot_use_does_not_come_in()
    {
        var hidden = scene.Catalog.Video();
        scene.Kept.Add(hidden.Id);

        Assert.Equal(CompanyTrainingErrors.VideoNotAllowed, (await Structure(new FakeCheckpointModels([], scene.Video.Id), hidden.Id)).Error);
        Assert.Empty(scene.Catalog.Journal);
    }

    [Fact]
    public async Task Another_companys_game_is_as_if_it_did_not_exist()
    {
        var (its, foreign) = (scene.Catalog.Game(company: scene.Company), scene.Catalog.Game(company: Guid.NewGuid()));
        var trainings = new ForeignGames(foreign.Id);
        var (games, at) = (scene.Catalog.Games, scene.Catalog);
        var between = new PlaceCompanyTrainingGames(scene.Door, trainings, new PlaceCourseGames(at.Access, at.Courses, games, games, at.CourseChanges));
        var middle = new PlaceCompanyTrainingCheckpoints(scene.Door, trainings, new PlaceVideoCheckpoints(at.Access, at.Courses, games, games, at.Changes));
        PlaceCompanyTrainingGamesCommand Between(Guid game) => new(scene.Course.Id, [new CourseModulePlacement(game, 1)]);
        PlaceCompanyTrainingCheckpointsCommand Middle(Guid game) => new(scene.Course.Id, scene.Video.Id, [new VideoCheckpoint(5, game)]);

        Assert.Equal(CompanyGameErrors.NotFound, (await between.HandleAsync(Between(foreign.Id), default)).Error);
        Assert.Equal(CompanyGameErrors.NotFound, (await middle.HandleAsync(Middle(foreign.Id), default)).Error);
        Assert.Empty(at.Journal);
        Assert.True((await between.HandleAsync(Between(its.Id), default)).IsSuccess);
        Assert.True((await middle.HandleAsync(Middle(its.Id), default)).IsSuccess);
        Assert.Equal(scene.Company, trainings.Asked);
    }

    [Fact]
    public async Task Its_picture_is_changed_by_who_builds_it_and_shown_to_who_sees_it()
    {
        var (at, bronze) = (scene.Catalog, new CompanyTrainingScene { Plan = CompanyPlan.Bronze });
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 1];
        CoverFile File() => new(new MemoryStream(jpeg), "image/jpeg", jpeg.Length);
        static SetCompanyTrainingCover Set(CompanyTrainingScene on) =>
            new(on.Door, new SetCourseCover(on.Catalog.Access, on.Catalog.Courses, on.Catalog.CourseChanges));
        var get = new GetCompanyTrainingCover(scene.Door, at.Courses);

        Assert.Equal(CatalogErrors.CoverNotFound, (await get.HandleAsync(new CompanyTrainingCoverQuery(scene.Course.Id), default)).Error);
        Assert.True((await Set(scene).HandleAsync(new SetCompanyTrainingCoverCommand(scene.Course.Id, File()), default)).IsSuccess);
        Assert.Equal(jpeg, (await get.HandleAsync(new CompanyTrainingCoverQuery(scene.Course.Id), default)).Value.Data);
        // the door comes before the file: with none sent, who may not change the training is told that, and who may, what is missing
        Assert.Equal(PlanRefusal.Of(PlanFeature.Grid), (await Set(bronze).HandleAsync(new SetCompanyTrainingCoverCommand(bronze.Course.Id, null), default)).Error);
        Assert.Equal(CatalogErrors.CoverMissing, (await Set(scene).HandleAsync(new SetCompanyTrainingCoverCommand(scene.Course.Id, null), default)).Error);

        var removed = await new RemoveCompanyTrainingCover(scene.Door, new RemoveCourseCover(at.Access, at.Courses, at.CourseChanges))
            .HandleAsync(new RemoveCompanyTrainingCoverCommand(scene.Course.Id), default);
        Assert.Null(removed.Value.CoverContentType);
    }

    private GetCompanyTraining Open() => new(scene.Door, scene.Catalog.Courses, scene.Blocked);

    private Task<Result<PlatformCourse>> Structure(FakeCheckpointModels models, params Guid[] videos)
    {
        var at = scene.Catalog;
        return new SetCompanyTrainingStructure(
                scene.Door, scene.Blocked, new SetCourseStructure(at.Access, at.VideoRules, at.Courses, at.CourseChanges), models, at.UnitOfWork)
            .HandleAsync(new SetCompanyTrainingStructureCommand(scene.Course.Id,
                [new CourseLessonDraft(null, "Dia 1", null, [.. videos.Select(id => new CourseLessonVideoDraft(id, null))])]), default);
    }

    /// <summary>The games the models have in the middle of their videos.</summary>
    private sealed class FakeCheckpointModels(List<string> journal, params Guid[] videos) : ITrainingCheckpointModels
    {
        public List<Guid> Brought { get; } = [];

        public Task<IReadOnlyList<Guid>> VideosOfAsync(Guid courseId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Guid>>(videos);

        public Task BringFromModelsAsync(Guid courseId, IReadOnlyCollection<Guid> addedVideoIds, CancellationToken cancellationToken)
        {
            journal.Add("games:brought");
            Brought.AddRange(addedVideoIds);
            return Task.CompletedTask;
        }
    }

    /// <summary>Knows only which game is another company's.</summary>
    private sealed class ForeignGames(Guid foreign) : IProgramTrainings
    {
        public Guid Asked { get; private set; }

        public Task<bool> HasForeignGamesAsync(IReadOnlyCollection<Guid> gameIds, Guid tenantId, CancellationToken cancellationToken)
        {
            Asked = tenantId;
            return Task.FromResult(gameIds.Contains(foreign));
        }

        public Task<Result<ProgramTraining>> FindAsync(Guid tenantId, Guid sipatId, bool changes, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Guid> CourseOfAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public void Publish(Guid sipatId) => throw new NotSupportedException();

        public void SetPeriod(Guid sipatId, DateTimeOffset startsAt, DateTimeOffset endsAt) => throw new NotSupportedException();

        public Task<ProgramUse> UseAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task DeleteAsync(ProgramTraining training, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
