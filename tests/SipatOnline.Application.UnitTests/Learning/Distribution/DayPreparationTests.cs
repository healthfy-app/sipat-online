using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Distribution;

/// <summary>What each day is delivered with, and what stops all of them before anything is delivered.</summary>
public sealed class DayPreparationTests
{
    private static readonly Guid Training = Guid.NewGuid();
    private readonly PlatformCourseVideo opening = DayScene.House("Abertura");
    private readonly PlatformCourseVideo heights = DayScene.House("Altura");
    private readonly FakeGrids grids = new([]);
    private readonly FakeCheckpoints stops = new([]);

    [Fact]
    public async Task A_training_gives_its_days_its_own_games_where_it_has_them()
    {
        var titulo = Guid.NewGuid();
        grids.Kept[Training] = new TrainingGrid([new GridLesson(titulo, "Segunda")],
            [new PlacedVideo(opening.Id, titulo), new PlacedVideo(heights.Id, titulo)], [new GridGame(DayScene.Quiz, 1, 0)]);
        stops.Of(Training)[heights.Id] = [new VideoCheckpoint(5, DayScene.Puzzle)];
        stops.Models.Add(new ModelCheckpoint(opening.Id, Guid.NewGuid(), DateTimeOffset.UnixEpoch, new VideoCheckpoint(9, DayScene.Puzzle)));
        var day = new ProgramDay(titulo, "Segunda", null, "EPI", [opening.Id, heights.Id], [DayScene.Quiz]);

        var its = Assert.Single((await PrepareAsync(Training, day)).Value);
        var program = Assert.Single((await PrepareAsync(null, day)).Value);

        Assert.Equal((titulo, "Segunda", "EPI", PlatformCourseStatus.Published), (its.Id, its.Title, its.Description, its.Status));
        Assert.Equal([new CourseModulePlacement(DayScene.Quiz, 1)], its.Modules);
        Assert.Equal([0, 1], its.Videos.Select(video => video.Checkpoints.Count));
        // a program has no training behind it: the models' games, and the ones between after the last video
        Assert.Equal([new CourseModulePlacement(DayScene.Quiz, 2)], program.Modules);
        Assert.Equal([1, 0], program.Videos.Select(video => video.Checkpoints.Count));
    }

    [Fact]
    public async Task One_day_that_cannot_be_delivered_stops_them_all_and_is_said_by_its_name()
    {
        var extra = DayScene.Extra("abc");
        var good = new ProgramDay(Guid.NewGuid(), "Segunda", null, null, [opening.Id], []);
        async Task<DomainError> Refused(ProgramDay day) => (await PrepareAsync(null, good, day with { Title = "Terça" }, good with { VideoIds = [] })).Error;

        Assert.Equal(DistributionErrors.DayEmpty("Terça"), await Refused(good with { VideoIds = null! }));
        Assert.Equal(DistributionErrors.DayEmpty("Terça"), await Refused(good with { VideoIds = [extra.Id] }));
        Assert.Equal(DistributionErrors.DayVideoGone("Terça"), await Refused(good with { VideoIds = [extra.Id, Guid.NewGuid()] }));
        Assert.Equal(DistributionErrors.ActivitiesInvalid, await Refused(good with { GameIds = [Guid.NewGuid()] }));
        Assert.Equal(DistributionErrors.DayEmpty("Segunda"), await Refused(good));

        Task<Result<List<PlatformCourse>>> PrepareAsync(Guid? training, params ProgramDay[] days) => this.PrepareAsync(training, [extra], days);
    }

    private Task<Result<List<PlatformCourse>>> PrepareAsync(Guid? training, params ProgramDay[] days) => PrepareAsync(training, [], days);

    private Task<Result<List<PlatformCourse>>> PrepareAsync(Guid? training, PlatformCourseVideo[] others, ProgramDay[] days) =>
        new DayPreparation(grids, stops, new ModelCheckpoints(stops), new FakeVideoLibrary([], [opening, heights, .. others]),
            new CourseSnapshots(DayScene.Games()), new FixedClock(DayScene.Now)).PrepareAsync(days, training, default);
}
