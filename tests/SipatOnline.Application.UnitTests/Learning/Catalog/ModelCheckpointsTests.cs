using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Catalog;

/// <summary>Which games in the middle a video brings from the operation's models.</summary>
public sealed class ModelCheckpointsTests
{
    private static readonly Guid Video = Guid.NewGuid();
    private static readonly Guid Course = Guid.NewGuid();
    private readonly List<string> journal = [];
    private readonly FakeCheckpoints stops;

    public ModelCheckpointsTests() => stops = new FakeCheckpoints(journal);

    [Fact]
    public async Task They_are_those_of_the_oldest_model_that_has_any_in_time_order()
    {
        var (first, second) = (new Guid("00000000-0000-0000-0000-000000000001"), new Guid("00000000-0000-0000-0000-000000000002"));
        stops.Models.AddRange([Stop(Guid.Empty, days: 1, 5), Stop(second, days: 0, 7), Stop(first, days: 0, 30), Stop(first, days: 0, 20)]);

        await new ModelCheckpoints(stops).BringAsync(Course, [Video, Guid.NewGuid()], default);

        Assert.Equal([20, 30], Assert.Single(stops.Of(Course)).Value.Select(stop => stop.TimeMilliseconds));
    }

    [Fact]
    public async Task Only_a_video_that_has_them_brings_them()
    {
        stops.Models.Add(Stop(Guid.NewGuid(), days: 0, 5));
        var models = new ModelCheckpoints(stops);

        await models.BringAsync(Course, [Guid.NewGuid()], default);
        await models.BringAsync(Course, [], default);
        Assert.Empty(journal);
        await models.BringAsync(Course, [Video], default);

        Assert.Equal([5], stops.Of(Course)[Video].Select(stop => stop.TimeMilliseconds));
    }

    private static ModelCheckpoint Stop(Guid model, int days, long at) =>
        new(Video, model, DateTimeOffset.UnixEpoch.AddDays(days), new VideoCheckpoint(at, Guid.NewGuid()));
}
