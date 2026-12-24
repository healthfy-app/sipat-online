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

        var changed = await Rename("SIPAT 2027");

        Assert.Equal(("SIPAT 2027", "Texto", PlatformCourseStatus.Published, true, GamificationGameType.Memory),
            (changed.Value.Title, changed.Value.Description, changed.Value.Status, changed.Value.GamificationEnabled, changed.Value.GameType));
        Assert.Equal("SIPAT 2027", scene.Catalog.Courses.Followed[scene.Course.Id]);
        Assert.Equal(CatalogErrors.TitleInvalid, (await Rename(" ")).Error);
    }

    [Fact]
    public async Task What_the_operation_changed_while_the_company_wrote_the_name_stays_changed()
    {
        var kept = scene.Catalog.Courses.Kept;
        scene.Catalog.Grids.WhileWaiting = () =>
            kept[scene.Course.Id] = kept[scene.Course.Id] with { Status = PlatformCourseStatus.Draft, GamificationEnabled = !scene.Course.GamificationEnabled };

        var changed = await Rename("SIPAT 2027");

        Assert.Equal(("SIPAT 2027", PlatformCourseStatus.Draft, !scene.Course.GamificationEnabled),
            (changed.Value.Title, changed.Value.Status, changed.Value.GamificationEnabled));
    }

    [Fact]
    public async Task A_video_new_in_the_training_brings_its_games_in_the_same_transaction()
    {
        var added = scene.Catalog.Video("Escadas");
        Model(scene.Video.Id);
        Model(added.Id);

        var changed = await Structure(scene.Video.Id, added.Id);

        Assert.Equal([scene.Video, added], changed.Value.Videos);
        Assert.Equal([added.Id], scene.Catalog.Stops.Of(scene.Course.Id).Keys);
        // the inner transaction joins the outer one, which commits last
        Assert.Equal(["begin", "course:held", "begin", "course:held", "course:grid", "audit:learning.platform_course.structure_changed", "commit",
            "course:stops", "commit"],
            scene.Catalog.Journal);
    }

    [Fact]
    public async Task With_nothing_new_nothing_is_brought_and_a_refused_change_commits_nothing()
    {
        Model(scene.Video.Id);

        Assert.True((await Structure(scene.Video.Id)).IsSuccess);
        Assert.DoesNotContain("course:stops", scene.Catalog.Journal);

        scene.Catalog.Journal.Clear();
        Assert.Equal(CatalogErrors.PublishedRequiresVideo, (await Structure()).Error);
        Assert.Equal(["begin", "course:held", "begin", "course:held"], scene.Catalog.Journal);
    }

    [Fact]
    public async Task A_video_the_company_cannot_use_does_not_come_in()
    {
        var hidden = scene.Catalog.Video();
        scene.Kept.Add(hidden.Id);

        Assert.Equal(CompanyTrainingErrors.VideoNotAllowed, (await Structure(hidden.Id)).Error);
        Assert.Empty(scene.Catalog.Journal);
    }

    [Fact]
    public async Task Another_companys_game_is_as_if_it_did_not_exist()
    {
        var (its, foreign) = (scene.Catalog.Game(company: scene.Company), scene.Catalog.Game(company: Guid.NewGuid()));
        var trainings = new ForeignGames(foreign.Id);
        var (games, at) = (scene.Catalog.Games, scene.Catalog);
        var between = new PlaceCompanyTrainingGames(scene.Door, trainings, new PlaceCourseGames(at.Access, games, at.CourseChanges));
        var middle = new PlaceCompanyTrainingCheckpoints(scene.Door, trainings, new PlaceVideoCheckpoints(at.Access, at.Courses, games, at.Grids, at.Stops, at.Changes));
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

    private Task<Result<PlatformCourse>> Rename(string title) => new UpdateCompanyTraining(scene.Door, scene.Catalog.DetailsChange)
        .HandleAsync(new UpdateCompanyTrainingCommand(scene.Course.Id, title, "Texto"), default);

    /// <summary>A model of the operation with a game in the middle of this video.</summary>
    private void Model(Guid video) =>
        scene.Catalog.Stops.Models.Add(new ModelCheckpoint(video, Guid.NewGuid(), DateTimeOffset.UnixEpoch, new VideoCheckpoint(5, Guid.NewGuid())));

    private Task<Result<PlatformCourse>> Structure(params Guid[] videos)
    {
        var at = scene.Catalog;
        return new SetCompanyTrainingStructure(
                scene.Door, scene.Blocked, new SetCourseStructure(at.Access, at.VideoRules, at.CourseChanges),
                at.Grids, new ModelCheckpoints(at.Stops), at.UnitOfWork)
            .HandleAsync(new SetCompanyTrainingStructureCommand(scene.Course.Id,
                [new CourseLessonDraft(null, "Dia 1", null, [.. videos.Select(id => new CourseLessonVideoDraft(id, null))])]), default);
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

        public Task<Guid?> CourseOfAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task HoldAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DomainError?> PublishAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DomainError?> SetPeriodAsync(Guid sipatId, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProgramUse> HoldUseAsync(Guid sipatId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task DeleteAsync(ProgramTraining training, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
