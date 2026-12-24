using System.Net;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Quality;

/// <summary>
/// What is kept of a report of playback quality, sent once or again, and the values that are refused.
/// </summary>
public sealed class PlaybackQualityReportApiTests : PlaybackReportScene
{
    [DockerFact]
    public async Task Records_a_report_once_and_keeps_the_last_values()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = Factory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var id = Guid.NewGuid();
            await Post(participant, seed, Body(seed, id, stallCount: 1), HttpStatusCode.NoContent);
            await Post(participant, seed, Body(seed, id, stallCount: 3), HttpStatusCode.NoContent);

            var rows = await Rows(factory, id);
            var row = Assert.Single(rows);
            Assert.Equal(3, row.StallCount);
            Assert.Equal(seed.TrackId, row.TrackId);
            Assert.Equal(seed.VideoId, row.VideoId);
            Assert.NotEqual(Guid.Empty, row.SipatEventId);
            Assert.Equal(DefaultTenant, row.TenantId);
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Keeps_the_way_the_file_came_and_why_the_server_was_needed()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = Factory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");

            // an app opened before this was measured sends neither: the report is kept as it always was
            var before = Guid.NewGuid();
            await Post(participant, seed, Body(seed, before, stallCount: 0), HttpStatusCode.NoContent);
            var old = Assert.Single(await Rows(factory, before));
            Assert.Null(old.Delivery);
            Assert.Null(old.FallbackReason);

            var id = Guid.NewGuid();
            var straight = Body(seed, id, stallCount: 0);
            straight["delivery"] = "storage";
            straight["fallbackReason"] = null;
            await Post(participant, seed, straight, HttpStatusCode.NoContent);
            var first = Assert.Single(await Rows(factory, id));
            Assert.Equal("storage", first.Delivery);
            Assert.Null(first.FallbackReason);

            // the same playback, later: the storage stopped in the middle and the file went on through the API
            var rerouted = Body(seed, id, stallCount: 1);
            rerouted["delivery"] = "server";
            rerouted["fallbackReason"] = "stall";
            await Post(participant, seed, rerouted, HttpStatusCode.NoContent);
            var second = Assert.Single(await Rows(factory, id));
            Assert.Equal("server", second.Delivery);
            Assert.Equal("stall", second.FallbackReason);

            foreach (var (field, value) in new[] { ("delivery", "cdn"), ("delivery", "Server"), ("fallbackReason", "because"), ("fallbackReason", "") })
            {
                var invalid = Body(seed, Guid.NewGuid(), stallCount: 0);
                invalid[field] = value;
                var refused = await Post(participant, seed, invalid, HttpStatusCode.BadRequest);
                Assert.Equal("learning.playback_quality_invalid", refused.GetProperty("code").GetString());
            }
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Refuses_invalid_values()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = Factory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var id = Guid.NewGuid();
            var body = Body(seed, id, stallCount: 0);
            body["stallMs"] = -1;
            var refused = await Post(participant, seed, body, HttpStatusCode.BadRequest);
            Assert.Equal("learning.playback_quality_invalid", refused.GetProperty("code").GetString());

            var unknownDevice = Body(seed, id, stallCount: 0);
            unknownDevice["device"] = "fridge";
            var refusedDevice = await Post(participant, seed, unknownDevice, HttpStatusCode.BadRequest);
            Assert.Equal("learning.playback_quality_invalid", refusedDevice.GetProperty("code").GetString());
            Assert.Empty(await Rows(factory, id));
        }
        finally { await Cleanup(factory, seed); }
    }
}
