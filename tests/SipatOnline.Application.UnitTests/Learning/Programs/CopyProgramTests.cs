using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Programs.Ready;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Programs;

/// <summary>A training started from another one of the company: the same training, with dates to be given to it.</summary>
public sealed class CopyProgramTests
{
    private static readonly DateOnly Monday = new(2027, 4, 5);

    private readonly CatalogScene scene = new(Guid.NewGuid());
    private readonly FakeProgramContents contents;
    private readonly JournaledTrainings trainings;
    private readonly ProgramTraining lastYear;
    private readonly ProgramTraining thisYear;
    private readonly PlatformCourseVideo heights;
    private readonly PlatformCourseVideo noise;
    private readonly Guid quiz;

    public CopyProgramTests()
    {
        (lastYear, thisYear) = (Training(Monday.AddYears(-1)), Training(Monday));
        trainings = new JournaledTrainings(scene.Journal) { Training = thisYear, Others = { lastYear } };
        contents = new FakeProgramContents(scene.Journal);
        (heights, noise, quiz) = (scene.Video("Altura"), scene.Video("Ruído"), scene.Game().Id);
        scene.Grids.Kept[lastYear.CourseId] = TrainingGrid.Empty.WithDays(
        [
            new ProgramDay(Guid.NewGuid(), "Segunda", Monday.AddYears(-1), "Quedas", [heights.Id], [quiz], [new ProgramGamePlace(quiz, 0)]),
            new ProgramDay(Guid.NewGuid(), "Terça", Monday.AddYears(-1).AddDays(1), null, [noise.Id], []),
        ]);
    }

    [Fact]
    public async Task It_has_the_same_days_of_its_own_and_none_has_a_date_yet()
    {
        var before = DaysOf(lastYear);

        var copy = (await CopyAsync()).Value;

        Assert.Equal(
            [("Segunda", null, "Quedas", heights.Id, 1), ("Terça", null, null, noise.Id, 0)],
            copy.Select(day => (day.Title, day.Date, day.Subject, Assert.Single(day.VideoIds), day.GameIds.Count)));
        Assert.Equal([new ProgramGamePlace(quiz, 0)], copy[0].GamePlaces!);
        Assert.Equal(copy.Select(day => day.Id), DaysOf(thisYear).Select(day => day.Id));
        Assert.Empty(copy.Select(day => day.Id).Intersect(before.Select(day => day.Id)));
        Assert.Equal(before.Select(day => (day.Id, day.Date)), DaysOf(lastYear).Select(day => (day.Id, day.Date)));
    }

    [Fact]
    public async Task The_games_a_plan_leaves_out_come_along_and_nobody_sees_them()
    {
        var copy = (await CopyAsync(hasGames: false)).Value;

        Assert.All(copy, day => Assert.Empty(day.GameIds));
        Assert.Equal([1, 0], DaysOf(thisYear).Select(day => day.GameIds.Count));
        Assert.Equal([new ProgramGamePlace(quiz, 0)], DaysOf(thisYear)[0].GamePlaces!);
    }

    [Fact]
    public async Task The_games_in_the_middle_of_its_videos_are_the_ones_the_other_has_even_where_it_has_none()
    {
        var (kept, model) = (new VideoCheckpoint(10_000, quiz), new VideoCheckpoint(20_000, quiz));
        scene.Stops.Of(lastYear.CourseId)[heights.Id] = [kept];
        foreach (var video in new[] { heights, noise }) scene.Stops.Models.Add(new ModelCheckpoint(video.Id, Guid.NewGuid(), DateTimeOffset.UnixEpoch, model));

        await CopyAsync();

        Assert.Equal([kept], scene.Stops.Of(thisYear.CourseId)[heights.Id]);
        Assert.Empty(scene.Stops.Of(thisYear.CourseId)[noise.Id]);
    }

    [Fact]
    public async Task How_the_days_open_and_the_cover_come_along_and_the_limit_date_stays_its_own()
    {
        contents.Schedule = new TrainingSchedule(Monday.AddDays(11), OpensByDay: false);
        contents.Others[lastYear.CourseId] = new TrainingSchedule(Monday.AddYears(-1).AddDays(4), OpensByDay: true);

        await CopyAsync();

        Assert.Equal(new TrainingSchedule(Monday.AddDays(11), OpensByDay: true), contents.Schedule);
        Assert.Equal([(lastYear.CourseId, thisYear.CourseId)], contents.Covers);
    }

    [Fact]
    public async Task Everything_is_kept_together_or_the_training_stays_as_it_was()
    {
        string[] days = ["begin", "begin", "hold", "course:grid", "audit:sipat.plan.saved", "commit", "course:stops"];

        await CopyAsync();
        Assert.Equal([.. days, "course:cover", "commit"], scene.Journal);

        scene.Journal.Clear();
        contents.CoverFails = new IOException("Broken.");
        await Assert.ThrowsAsync<IOException>(CopyAsync);
        // the days had joined the transaction, which ends without its commit
        Assert.Equal(days, scene.Journal);
    }

    [Fact]
    public async Task One_with_no_days_has_nothing_to_give()
    {
        scene.Grids.Kept.Remove(lastYear.CourseId);

        Assert.Equal(ProgramErrors.EmptyToCopy, (await CopyAsync()).Error);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task A_day_that_can_no_longer_be_saved_stops_the_copy_and_is_said_by_its_name()
    {
        scene.Library.Videos.Remove(noise.Id);

        var copy = await CopyAsync();

        Assert.Equal(ProgramDayErrors.VideoNotFound("Terça") with { Kind = ErrorKind.Validation }, copy.Error);
        Assert.Equal(["begin"], scene.Journal);
        Assert.Empty(contents.Covers);
    }

    private ProgramTraining Training(DateOnly first) => new(
        Guid.NewGuid(), scene.Tenant.CurrentTenantId!.Value.Value, Guid.NewGuid(), Cancelled: false, Published: false,
        new DateTimeOffset(first.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero), new DateTimeOffset(first.AddDays(2).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));

    private IReadOnlyList<ProgramDay> DaysOf(ProgramTraining training) => scene.Grids.Kept[training.CourseId].Days();

    private Task<Result<IReadOnlyList<ProgramDay>>> CopyAsync() => CopyAsync(hasGames: true);

    private Task<Result<IReadOnlyList<ProgramDay>>> CopyAsync(bool hasGames)
    {
        var days = new ProgramScene(scene, trainings, contents) { HasGames = hasGames };
        return new CopyProgram(days.Reading, days.Saving, trainings, contents, scene.Stops, scene.UnitOfWork)
            .HandleAsync(new CopyProgramCommand(thisYear.Id, lastYear.Id), default);
    }
}
