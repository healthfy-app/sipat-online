using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Catalog;

/// <summary>
/// The playback session of a participant: the ranges it accepts, whose it is, that it survives a restart of the API
/// and ends with the assignment.
/// </summary>
public sealed class PlaybackSessionApiTests : CatalogPlaybackScene
{
    [DockerFact]
    public async Task Refuses_media_of_a_revoked_assignment()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            using (var allowed = await participant.GetAsync($"/api/learning/lessons/{seed.LessonId}/media"))
            {
                Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
            }

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
                await db.LearningAssignments.ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, DateTimeOffset.UtcNow));
            }

            using var refused = await participant.GetAsync($"/api/learning/lessons/{seed.LessonId}/media");
            Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Accepts_plausible_ranges_and_refuses_impossible_ones()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var sessionId = await StartSession(participant, seed);
            var ranges = $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/ranges";
            await Call(participant, ranges, HttpMethod.Post,
                new { sessionId, startMilliseconds = 0, endMilliseconds = 899, positionMilliseconds = 899 });
            var refused = await Call(participant, ranges, HttpMethod.Post,
                new { sessionId, startMilliseconds = 899, endMilliseconds = 3_600_000, positionMilliseconds = 899 }, HttpStatusCode.BadRequest);
            Assert.Equal("learning.evidence_invalid", refused.GetProperty("code").GetString());
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Refuses_a_session_of_another_participant()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString);
        var seed = await Seed(factory, "second-participant");
        try
        {
            using var first = Client(factory);
            using var second = Client(factory);
            await Login(first, "participant-demo");
            await Login(second, "second-participant");
            var sessionId = await StartSession(first, seed);
            var refused = await Call(second, $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/ranges", HttpMethod.Post,
                new { sessionId, startMilliseconds = 0, endMilliseconds = 500, positionMilliseconds = 500 }, HttpStatusCode.BadRequest);
            Assert.Equal("learning.evidence_invalid", refused.GetProperty("code").GetString());
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Keeps_sessions_across_an_api_restart()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        var connectionString = postgres.ConnectionString;
        Guid sessionId;
        Seeded seed;
        var first = CatalogFactory(connectionString);
        try
        {
            seed = await Seed(first);
            using var participant = Client(first);
            await Login(participant, "participant-demo");
            sessionId = await StartSession(participant, seed);
        }
        finally { await first.DisposeAsync(); }

        await using var restarted = CatalogFactory(connectionString);
        try
        {
            await using (var scope = restarted.Services.CreateAsyncScope())
                await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
            using var participant = Client(restarted);
            await Login(participant, "participant-demo");
            await Call(participant, $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/ranges", HttpMethod.Post,
                new { sessionId, startMilliseconds = 0, endMilliseconds = 500, positionMilliseconds = 500 });
        }
        finally { await Cleanup(restarted, seed); }
    }

    private static async Task<Guid> StartSession(HttpClient participant, Seeded seed)
    {
        var playback = await Call(participant, $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/playback", HttpMethod.Post, new { });
        return playback.GetProperty("sessionId").GetGuid();
    }
}
