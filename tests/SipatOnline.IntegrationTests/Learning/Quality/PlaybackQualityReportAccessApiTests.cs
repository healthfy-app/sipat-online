using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Quality;

/// <summary>
/// Who a report belongs to comes from the session and never from the body: other lessons, ids of others and missing
/// antiforgery are refused.
/// </summary>
public sealed class PlaybackQualityReportAccessApiTests : PlaybackReportScene
{
    [DockerFact]
    public async Task Ignores_tenant_and_participant_sent_in_the_body()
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
            body["tenantId"] = Guid.NewGuid();
            body["participantId"] = Guid.NewGuid();
            await Post(participant, seed, body, HttpStatusCode.NoContent);

            var row = Assert.Single(await Rows(factory, id));
            Assert.Equal(DefaultTenant, row.TenantId);
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var userId = await db.Users.Where(user => user.EmployeeIdentifier == "participant-demo")
                .Select(user => user.Id).SingleAsync();
            Assert.Equal(userId, row.ParticipantId);
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Refuses_a_lesson_that_is_not_assigned()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = Factory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var id = Guid.NewGuid();
            var otherLesson = Body(seed, id, stallCount: 0);
            otherLesson["lessonId"] = Guid.NewGuid();
            var refused = await Post(participant, seed, otherLesson, HttpStatusCode.NotFound);
            Assert.Equal("learning.lesson_not_found", refused.GetProperty("code").GetString());

            var otherTrack = await Post(participant, seed with { TrackId = Guid.NewGuid() }, Body(seed, id, stallCount: 0), HttpStatusCode.NotFound);
            Assert.Equal("learning.lesson_not_found", otherTrack.GetProperty("code").GetString());
            Assert.Empty(await Rows(factory, id));
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Refuses_an_id_already_used_by_someone_else()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = Factory(postgres.ConnectionString);
        var seed = await Seed(factory, "second-participant");
        try
        {
            using var first = Client(factory);
            using var second = Client(factory);
            await Login(first, "participant-demo");
            await Login(second, "second-participant");
            await AssignSecond(factory, seed);
            var id = Guid.NewGuid();
            await Post(first, seed, Body(seed, id, stallCount: 2), HttpStatusCode.NoContent);
            var refused = await Post(second, seed, Body(seed, id, stallCount: 9), HttpStatusCode.BadRequest);
            Assert.Equal("learning.playback_quality_invalid", refused.GetProperty("code").GetString());

            var row = Assert.Single(await Rows(factory, id));
            Assert.Equal(2, row.StallCount);
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Refuses_without_antiforgery()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = Factory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            using var ranges = new HttpRequestMessage(HttpMethod.Post,
                $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/ranges")
            { Content = JsonContent.Create(new { sessionId = Guid.NewGuid(), startMilliseconds = 0, endMilliseconds = 1, positionMilliseconds = 1 }) };
            using var rangesResponse = await participant.SendAsync(ranges);

            var id = Guid.NewGuid();
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/learning/tracks/{seed.TrackId}/playback-quality")
            { Content = JsonContent.Create(Body(seed, id, stallCount: 0)) };
            using var response = await participant.SendAsync(request);
            Assert.Equal(rangesResponse.StatusCode, response.StatusCode);
            Assert.NotEqual(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Empty(await Rows(factory, id));
        }
        finally { await Cleanup(factory, seed); }
    }

    private static async Task AssignSecond(WebApplicationFactory<Program> factory, Seeded seed)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var userId = await db.Users.Where(user => user.EmployeeIdentifier == "second-participant")
            .Select(user => user.Id).SingleAsync();
        var updated = await db.LearningAssignments
            .Where(item => item.TrackId == seed.TrackId && item.ParticipantId == userId)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, (DateTimeOffset?)null));
        if (updated > 0) return;
        var template = await db.LearningAssignments.AsNoTracking().Where(item => item.TrackId == seed.TrackId).FirstAsync();
        db.LearningAssignments.Add(new LearningAssignmentEntity
        {
            Id = Guid.NewGuid(),
            TenantId = template.TenantId,
            TrackId = seed.TrackId,
            ParticipantId = userId,
            AssignedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
    }
}
