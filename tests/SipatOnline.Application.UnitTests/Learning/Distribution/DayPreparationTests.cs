using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Tests.Learning;

namespace SipatOnline.Application.UnitTests.Learning.Distribution;

/// <summary>What each day is delivered with, and what stops all of them before anything is delivered.</summary>
public sealed class DayPreparationTests
{
    private static readonly Guid Training = Guid.NewGuid();
    private readonly PlatformCourseVideo opening = DayScene.House("Abertura");
    private readonly PlatformCourseVideo heights = DayScene.House("Altura");
    private readonly PlatformCourseVideo extra = DayScene.Extra("abc");
    private readonly FakeGrids grids = new([]);
    private readonly FakeCheckpoints stops = new([]);

    [Fact]
    public async Task Each_day_has_its_own_games_where_the_training_has_them()
    {
        var titulo = Guid.NewGuid();
        grids.Kept[Training] = new TrainingGrid([new GridLesson(titulo, "Segunda")],
            [new PlacedVideo(opening.Id, titulo), new PlacedVideo(heights.Id, titulo)], [new GridGame(DayScene.Quiz, 1, 0)]);
        stops.Of(Training)[heights.Id] = [new VideoCheckpoint(5, DayScene.Puzzle)];
        // what the operation's models have in the middle of a video came with it when it was put in: delivering looks at none of them
        stops.Models.Add(new ModelCheckpoint(opening.Id, Guid.NewGuid(), DateTimeOffset.UnixEpoch, new VideoCheckpoint(9, DayScene.Puzzle)));

        var (its, content) = Assert.Single((await PrepareAsync(new ProgramDay(titulo, "Segunda", null, "EPI", [opening.Id, heights.Id], [DayScene.Quiz]))).Value);

        Assert.Equal((titulo, "Segunda", "EPI", PlatformCourseStatus.Published), (its.Id, its.Title, its.Description, its.Status));
        Assert.Equal([new CourseModulePlacement(DayScene.Quiz, 1)], its.Modules);
        Assert.Equal([0, 1], its.Videos.Select(video => video.Checkpoints.Count));
        Assert.Equal([DayScene.Quiz, DayScene.Puzzle], content.Modules.Select(game => game.Id));
    }

    [Fact]
    public async Task One_day_that_cannot_be_delivered_stops_them_all_and_is_said_by_its_name()
    {
        var good = new ProgramDay(Guid.NewGuid(), "Segunda", null, null, [opening.Id], []);
        async Task<DomainError> Refused(ProgramDay day) => (await PrepareAsync(good, day with { Title = "Terça" }, good with { VideoIds = [] })).Error;

        Assert.Equal(DistributionErrors.DayEmpty("Terça"), await Refused(good with { VideoIds = [] }));
        Assert.Equal(DistributionErrors.DayEmpty("Terça"), await Refused(good with { VideoIds = [extra.Id] }));
        Assert.Equal(DistributionErrors.DayVideoGone("Terça"), await Refused(good with { VideoIds = [extra.Id, Guid.NewGuid()] }));
        Assert.Equal(DistributionErrors.ActivitiesInvalid, await Refused(good with { GameIds = [Guid.NewGuid()] }));
        Assert.Equal(DistributionErrors.DayEmpty("Segunda"), await Refused(good));
    }

    private Task<Result<IReadOnlyList<PreparedDay>>> PrepareAsync(params ProgramDay[] days) =>
        new DayPreparation(grids, stops, new FakeVideoLibrary([], opening, heights, extra), new CourseSnapshots(SceneLibrary.Games()), new FixedClock(DayScene.Now))
            .PrepareAsync(days, Training, default);
}
