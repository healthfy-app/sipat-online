using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.Games;

/// <summary>Where the games are in a training: between its videos, and in the middle of them.</summary>
public sealed class GamePlacementTests
{
    private readonly CatalogScene scene = new();

    [Fact]
    public async Task A_game_goes_between_the_start_and_the_last_video()
    {
        var course = scene.Course(PlatformCourseStatus.Draft, null, scene.Video(), scene.Video());
        var game = scene.Game();

        Assert.True((await Place(course.Id, new CourseModulePlacement(game.Id, 0), new CourseModulePlacement(game.Id, 2))).IsSuccess);

        Assert.Equal([0, 2], scene.Grids.Kept[course.Id].Games.Select(place => place.AfterVideoCount));
        Assert.Equal(["begin", "course:held", "course:grid", "audit:learning.platform_course.modules_changed", "commit"], scene.Journal);
        Assert.Equal(GameErrors.PlacementInvalid, (await Place(course.Id, new CourseModulePlacement(game.Id, 3))).Error);
        Assert.Equal(GameErrors.PlacementInvalid, (await Place(course.Id, new CourseModulePlacement(game.Id, -1))).Error);
        // one that would open a Título of another training
        Assert.Equal(GameErrors.PlacementInvalid, (await Place(course.Id, new CourseModulePlacement(game.Id, 1, Guid.NewGuid()))).Error);
        Assert.Equal(GameErrors.PlacementInvalid, (await Place(course.Id, [.. Enumerable.Repeat(new CourseModulePlacement(game.Id, 1), 51)])).Error);
        Assert.Equal(GameErrors.ModuleNotFound, (await Place(course.Id, new CourseModulePlacement(Guid.NewGuid(), 1))).Error);
        Assert.Equal(CatalogErrors.CourseNotFound, (await Place(Guid.NewGuid())).Error);
    }

    [Fact]
    public async Task A_game_goes_after_a_video_that_whoever_came_first_left_there()
    {
        PlatformCourseVideo[] videos = [scene.Video(), scene.Video()];
        var course = scene.Course(PlatformCourseStatus.Draft, null, videos);
        scene.Grids.WhileWaiting = () => scene.Grids.Kept[course.Id] = scene.Grids.Kept[course.Id] with { Videos = [new PlacedVideo(videos[0].Id, null)] };

        Assert.Equal(GameErrors.PlacementInvalid, (await Place(course.Id, new CourseModulePlacement(scene.Game().Id, 2))).Error);
        Assert.Equal(["begin", "course:held"], scene.Journal);
    }

    [Fact]
    public async Task A_stop_is_inside_the_video_and_they_are_kept_in_the_order_they_come()
    {
        var video = scene.Video();
        var course = scene.Course(PlatformCourseStatus.Draft, null, video);
        var game = scene.Game();

        var changed = await Stop(course.Id, video.Id, new VideoCheckpoint(60_000, game.Id), new VideoCheckpoint(1, game.Id));

        Assert.Equal([1L, 60_000L], changed.Value.Checkpoints.Select(stop => stop.TimeMilliseconds));
        Assert.Equal(changed.Value.Checkpoints, scene.Stops.Of(course.Id)[video.Id]);
        var line = Assert.Single(scene.Audit.Records);
        Assert.Equal(("learning.platform_course.video_checkpoints_changed", "platform_course_video", video.Id.ToString("D")),
            (line.Action, line.SubjectType, line.SubjectId));
        Assert.Equal(GameErrors.CheckpointInvalid, (await Stop(course.Id, video.Id, new VideoCheckpoint(0, game.Id))).Error);
        Assert.Equal(GameErrors.CheckpointInvalid, (await Stop(course.Id, video.Id, new VideoCheckpoint(60_001, game.Id))).Error);
        Assert.Equal(GameErrors.ModuleNotFound, (await Stop(course.Id, video.Id, new VideoCheckpoint(1, Guid.NewGuid()))).Error);
    }

    [Fact]
    public async Task A_model_has_none_of_the_games_a_company_made_for_itself()
    {
        var (video, company) = (scene.Video(), Guid.NewGuid());
        var game = scene.Game("Jogo da Triwatt", company);
        var (model, its) = (scene.Course(PlatformCourseStatus.Draft, null, video), scene.Course(PlatformCourseStatus.Draft, company, video));
        var refused = GameErrors.OfACompany("Jogo da Triwatt");

        Assert.Equal(refused, (await Place(model.Id, new CourseModulePlacement(game.Id, 1))).Error);
        Assert.Equal(refused, (await Stop(model.Id, video.Id, new VideoCheckpoint(5, game.Id))).Error);
        Assert.True((await Place(its.Id, new CourseModulePlacement(game.Id, 1))).IsSuccess);
        Assert.True((await Stop(its.Id, video.Id, new VideoCheckpoint(5, game.Id))).IsSuccess);
    }

    [Fact]
    public async Task Only_a_video_of_the_training_kept_here_has_stops()
    {
        var external = scene.Video() with { Provider = VideoProvider.YouTube };
        var course = scene.Course(PlatformCourseStatus.Draft, null, external);

        Assert.Equal(GameErrors.ExternalNoCheckpoints, (await Stop(course.Id, external.Id)).Error);
        Assert.Equal(GameErrors.VideoNotInTraining, (await Stop(course.Id, scene.Video().Id)).Error);
        Assert.Equal(GameErrors.VideoNotInTraining, (await Stop(Guid.NewGuid(), external.Id)).Error);
    }

    [Fact]
    public async Task A_company_places_games_only_in_the_training_it_was_let_in_to()
    {
        var inside = new CatalogScene(Guid.NewGuid());
        var (its, another) = (inside.Course(), inside.Course());
        inside.Grant.Grant(CatalogPermission.TrainingActivities, its.Id);
        var place = new PlaceCourseGames(inside.Access, inside.GameRules, inside.CourseChanges);

        Assert.True((await place.HandleAsync(new PlaceCourseGamesCommand(its.Id, []), default)).IsSuccess);
        Assert.Equal(CatalogErrors.Forbidden, (await place.HandleAsync(new PlaceCourseGamesCommand(another.Id, []), default)).Error);
    }

    private Task<Result<PlatformCourse>> Place(Guid course, params CourseModulePlacement[] placements) =>
        new PlaceCourseGames(scene.Access, scene.GameRules, scene.CourseChanges)
            .HandleAsync(new PlaceCourseGamesCommand(course, placements), default);

    private Task<Result<PlatformCourseVideo>> Stop(Guid course, Guid video, params VideoCheckpoint[] stops) =>
        new PlaceVideoCheckpoints(scene.Access, scene.Courses, scene.GameRules, scene.Grids, scene.Stops, scene.Changes)
            .HandleAsync(new PlaceVideoCheckpointsCommand(course, video, stops), default);
}
