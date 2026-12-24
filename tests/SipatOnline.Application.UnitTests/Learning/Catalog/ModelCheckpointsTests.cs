using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Catalog;

/// <summary>Which games in the middle a video brings from the operation's models.</summary>
public sealed class ModelCheckpointsTests
{
    private static readonly Guid Video = Guid.NewGuid();
    private static readonly Guid Course = Guid.NewGuid();
    private readonly CatalogScene scene = new();

    private FakeCheckpoints Stops => scene.Stops;

    [Fact]
    public async Task They_are_those_of_the_oldest_model_that_has_any_in_time_order()
    {
        var (first, second) = (new Guid("00000000-0000-0000-0000-000000000001"), new Guid("00000000-0000-0000-0000-000000000002"));
        Stops.Models.AddRange([Stop(Guid.Empty, days: 1, 5), Stop(second, days: 0, 7), Stop(first, days: 0, 30), Stop(first, days: 0, 20)]);

        await scene.ModelStops.BringAsync(Course, [Video, Guid.NewGuid()], default);

        Assert.Equal([20, 30], Assert.Single(Stops.Of(Course)).Value.Select(stop => stop.TimeMilliseconds));
    }

    [Fact]
    public async Task Only_a_video_that_has_them_brings_them()
    {
        Stops.Models.Add(Stop(Guid.NewGuid(), days: 0, 5));

        await scene.ModelStops.BringAsync(Course, [Guid.NewGuid()], default);
        await scene.ModelStops.BringAsync(Course, [], default);
        Assert.Empty(scene.Journal);
        await scene.ModelStops.BringAsync(Course, [Video], default);

        Assert.Equal([5], Stops.Of(Course)[Video].Select(stop => stop.TimeMilliseconds));
    }

    [Fact]
    public async Task A_game_that_a_company_made_for_itself_does_not_come_with_the_video()
    {
        var model = Guid.NewGuid();
        Stops.Models.AddRange([Stop(model, days: 0, 5, scene.Game(company: Guid.NewGuid()).Id), Stop(model, days: 0, 9, scene.Game().Id)]);

        await scene.ModelStops.BringAsync(Course, [Video], default);

        Assert.Equal([9], Stops.Of(Course)[Video].Select(stop => stop.TimeMilliseconds));
    }

    private static ModelCheckpoint Stop(Guid model, int days, long at, Guid? game = null) =>
        new(Video, model, DateTimeOffset.UnixEpoch.AddDays(days), new VideoCheckpoint(at, game ?? Guid.NewGuid()));
}
