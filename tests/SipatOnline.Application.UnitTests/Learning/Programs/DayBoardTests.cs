using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Programs;

/// <summary>The days of a training written on the board.</summary>
public sealed class DayBoardTests
{
    private static readonly Guid Course = Guid.NewGuid();
    private readonly FakeGrids grids = new([]);
    private readonly FakeCheckpoints stops = new([]);

    private DayBoard Board => new(grids, new ModelCheckpoints(stops, new FakeGames([])));

    [Fact]
    public async Task Only_a_video_new_in_the_training_brings_the_games_of_the_models()
    {
        var (kept, added) = (Guid.NewGuid(), Guid.NewGuid());
        foreach (var video in new[] { kept, added })
            stops.Models.Add(new ModelCheckpoint(video, Guid.NewGuid(), DateTimeOffset.UnixEpoch, new VideoCheckpoint(5, Guid.NewGuid())));
        var day = new ProgramDay(Guid.NewGuid(), "Segunda", null, null, [kept], []);
        await Board.WriteAsync(Course, [day], default);
        stops.Of(Course).Clear();

        await Board.WriteAsync(Course, [day with { VideoIds = [added, kept] }], default);

        Assert.Equal([added], stops.Of(Course).Keys);
        Assert.Equal([added, kept], Assert.Single(await Board.ReadAsync(Course, default)).VideoIds);
    }

    [Fact]
    public async Task A_day_that_came_with_the_id_of_another_trainings_titulo_gets_one_of_its_own()
    {
        var (theirs, its) = (Guid.NewGuid(), Guid.NewGuid());
        grids.Kept[Guid.NewGuid()] = new TrainingGrid([new GridLesson(theirs, "Dela")], [], []);

        await Board.WriteAsync(Course, [new(theirs, "Segunda", null, null, [], []), new(its, "Terça", null, null, [], [])], default);

        var days = await Board.ReadAsync(Course, default);
        Assert.NotEqual(theirs, days[0].Id);
        Assert.Equal(("Segunda", its), (days[0].Title, days[1].Id));
    }
}
