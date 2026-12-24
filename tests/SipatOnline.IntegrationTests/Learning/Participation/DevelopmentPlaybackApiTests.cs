using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Identity.Endpoints.UserManagement;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Participation;

/// <summary>
/// The development sample plays and keeps the progress that was verified.
/// </summary>
public sealed class DevelopmentPlaybackApiTests
{
    [DockerFact]
    public async Task DevelopmentSample_PlaysAndPersistsVerifiedProgress()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        var clock = new TestClock(DateTimeOffset.UtcNow);
        await using var baseFactory = new SipatOnlineApiFactory(
            postgres.ConnectionString,
            developmentSampleEnabled: true);
        await using var factory = baseFactory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock)));
        await InitializeDatabaseAsync(factory);
        await InitializeDatabaseAsync(factory);

        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://integration-test.localhost"),
            AllowAutoRedirect = false
        });
        await SignInAdminAsync(client);

        using var adminTracksResponse = await client.GetAsync("/api/learning/tracks");
        // the company admin also takes the trainings
        Assert.Equal(HttpStatusCode.OK, adminTracksResponse.StatusCode);

        using var participationResponse = await client.GetAsync("/api/admin/learning/participation");
        Assert.Equal(HttpStatusCode.OK, participationResponse.StatusCode);
        using var participationJson = JsonDocument.Parse(
            await participationResponse.Content.ReadAsStringAsync());
        Assert.Contains(
            participationJson.RootElement.EnumerateArray(),
            row => row.GetProperty("loginIdentifier").GetString() == "participant-demo");
        // every progress row says which training it belongs to
        Dictionary<Guid, Guid> trainingOfTrack;
        await using (var scope = factory.Services.CreateAsyncScope())
            trainingOfTrack = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().LearningTracks.AsNoTracking()
                .ToDictionaryAsync(track => track.Id, track => track.SipatEventId);
        Assert.Equal(4, trainingOfTrack.Count);
        Assert.All(participationJson.RootElement.EnumerateArray(), row =>
            Assert.Equal(trainingOfTrack[row.GetProperty("trackId").GetGuid()], row.GetProperty("sipatEventId").GetGuid()));
        // and enough of the training to pick it, without the list of trainings
        Assert.All(participationJson.RootElement.EnumerateArray(), row =>
        {
            Assert.False(string.IsNullOrWhiteSpace(row.GetProperty("sipatTitle").GetString()));
            Assert.Equal("Published", row.GetProperty("sipatStatus").GetString());
            Assert.True(row.GetProperty("sipatEndsAt").GetDateTimeOffset() > row.GetProperty("sipatStartsAt").GetDateTimeOffset());
        });

        using var participantsResponse = await client.GetAsync("/api/admin/users/participants");
        Assert.Equal(HttpStatusCode.OK, participantsResponse.StatusCode);
        var participants = await participantsResponse.Content.ReadFromJsonAsync<UserListResponse>();
        Assert.NotNull(participants);
        // the administrator is a collaborator of the company like any other
        Assert.Equal(["admin-root", "participant-demo"], participants.Items.Select(item => item.LoginIdentifier).Order());

        using var participantClient = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://integration-test.localhost"),
                AllowAutoRedirect = false
            });
        await SignInParticipantAsync(participantClient);

        using var participantAdminReportResponse = await participantClient.GetAsync(
            "/api/admin/learning/participation");
        Assert.Equal(HttpStatusCode.Forbidden, participantAdminReportResponse.StatusCode);

        using var tracksResponse = await participantClient.GetAsync("/api/learning/tracks");
        Assert.Equal(HttpStatusCode.OK, tracksResponse.StatusCode);
        using var tracksJson = JsonDocument.Parse(await tracksResponse.Content.ReadAsStringAsync());
        var tracks = tracksJson.RootElement.EnumerateArray().ToArray();
        Assert.Equal(4, tracks.Length);
        Assert.Equal(
            new[]
            {
                "Ergonomia e atividade física",
                "Alimentação para uma vida saudável",
                "Comportamento seguro",
                "Demonstração técnica — vídeo e progresso"
            },
            tracks.Select(track => track.GetProperty("title").GetString()));
        Assert.Equal(4, tracks.Select(track => track.GetProperty("id").GetGuid()).Distinct().Count());
        var demoTrack = Assert.Single(
            tracks,
            track => track.GetProperty("title").GetString() == "Demonstração técnica — vídeo e progresso");
        var trackId = demoTrack.GetProperty("id").GetGuid();

        using var experienceResponse = await participantClient.GetAsync($"/api/learning/tracks/{trackId:D}");
        Assert.Equal(HttpStatusCode.OK, experienceResponse.StatusCode);
        using var experienceJson = JsonDocument.Parse(await experienceResponse.Content.ReadAsStringAsync());
        var lesson = Assert.Single(experienceJson.RootElement.GetProperty("lessons").EnumerateArray());
        Assert.Equal("Vídeo público de demonstração — flores (MDN)", lesson.GetProperty("title").GetString());
        var lessonId = lesson.GetProperty("id").GetGuid();

        var token = await GetAntiforgeryTokenAsync(participantClient);
        using var playbackResponse = await SendJsonWithAntiforgeryAsync(
            participantClient,
            HttpMethod.Post,
            $"/api/learning/tracks/{trackId:D}/lessons/{lessonId:D}/playback",
            new { },
            token);
        Assert.Equal(HttpStatusCode.OK, playbackResponse.StatusCode);
        using var playbackJson = JsonDocument.Parse(await playbackResponse.Content.ReadAsStringAsync());
        Assert.True(playbackJson.RootElement.GetProperty("isDevelopmentDemo").GetBoolean());
        Assert.Equal(
            "https://interactive-examples.mdn.mozilla.net/media/cc0-videos/flower.mp4",
            playbackJson.RootElement.GetProperty("url").GetString());
        Assert.Equal("video/mp4", playbackJson.RootElement.GetProperty("contentType").GetString());
        var sessionId = playbackJson.RootElement.GetProperty("sessionId").GetGuid();

        token = await GetAntiforgeryTokenAsync(participantClient);
        using var rangeResponse = await SendJsonWithAntiforgeryAsync(
            participantClient,
            HttpMethod.Post,
            $"/api/learning/tracks/{trackId:D}/lessons/{lessonId:D}/ranges",
            new
            {
                sessionId,
                startMilliseconds = 0,
                endMilliseconds = 2000,
                positionMilliseconds = 2000
            },
            token);
        Assert.Equal(HttpStatusCode.OK, rangeResponse.StatusCode);
        using var progressJson = JsonDocument.Parse(await rangeResponse.Content.ReadAsStringAsync());
        Assert.Equal(39, progressJson.RootElement.GetProperty("watchedPercentage").GetInt32());

        using var refreshedResponse = await participantClient.GetAsync($"/api/learning/tracks/{trackId:D}");
        Assert.Equal(HttpStatusCode.OK, refreshedResponse.StatusCode);
        using var refreshedJson = JsonDocument.Parse(await refreshedResponse.Content.ReadAsStringAsync());
        var refreshedLesson = Assert.Single(refreshedJson.RootElement.GetProperty("lessons").EnumerateArray());
        Assert.Equal(39, refreshedLesson.GetProperty("watchedPercentage").GetInt32());
        Assert.Equal(2000, refreshedLesson.GetProperty("lastPlaybackPositionMilliseconds").GetInt64());

        using var updatedParticipationResponse = await client.GetAsync("/api/admin/learning/participation");
        Assert.Equal(HttpStatusCode.OK, updatedParticipationResponse.StatusCode);
        using var updatedParticipationJson = JsonDocument.Parse(
            await updatedParticipationResponse.Content.ReadAsStringAsync());
        Assert.Contains(
            updatedParticipationJson.RootElement.EnumerateArray(),
            row =>
                row.GetProperty("trackId").GetGuid() == trackId &&
                row.GetProperty("progressPercentage").GetInt32() == 39);

        clock.Now = clock.Now.AddSeconds(2);
        foreach (var (end, coverage, completion, coursePercentage) in new[]
                 {
                     (4549, 89, false, 89),
                     (4550, 90, true, 100)
                 })
        {
            token = await GetAntiforgeryTokenAsync(participantClient);
            using var boundaryResponse = await SendJsonWithAntiforgeryAsync(
                participantClient,
                HttpMethod.Post,
                $"/api/learning/tracks/{trackId:D}/lessons/{lessonId:D}/ranges",
                new { sessionId, startMilliseconds = 2000, endMilliseconds = end, positionMilliseconds = end },
                token);
            Assert.Equal(HttpStatusCode.OK, boundaryResponse.StatusCode);
            using var boundary = JsonDocument.Parse(await boundaryResponse.Content.ReadAsStringAsync());
            Assert.Equal(coverage, boundary.RootElement.GetProperty("watchedPercentage").GetInt32());
            Assert.Equal(completion, boundary.RootElement.GetProperty("isCompleted").GetBoolean());

            using var detailResponse = await participantClient.GetAsync($"/api/learning/tracks/{trackId:D}");
            Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
            using var detail = JsonDocument.Parse(await detailResponse.Content.ReadAsStringAsync());
            Assert.Equal(coursePercentage, detail.RootElement.GetProperty("track").GetProperty("progressPercentage").GetInt32());
            Assert.Equal(completion ? 1 : 0, detail.RootElement.GetProperty("track").GetProperty("completedLessonCount").GetInt32());
            var persistedLesson = Assert.Single(detail.RootElement.GetProperty("lessons").EnumerateArray());
            Assert.Equal(coverage, persistedLesson.GetProperty("watchedPercentage").GetInt32());
            Assert.Equal(completion, persistedLesson.GetProperty("isCompleted").GetBoolean());

            using var listResponse = await participantClient.GetAsync("/api/learning/tracks");
            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
            using var list = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync());
            var listedTrack = Assert.Single(list.RootElement.EnumerateArray(),
                item => item.GetProperty("id").GetGuid() == trackId);
            Assert.Equal(coursePercentage, listedTrack.GetProperty("progressPercentage").GetInt32());

            using var reportResponse = await client.GetAsync("/api/admin/learning/participation");
            Assert.Equal(HttpStatusCode.OK, reportResponse.StatusCode);
            using var report = JsonDocument.Parse(await reportResponse.Content.ReadAsStringAsync());
            var reportedTrack = Assert.Single(report.RootElement.EnumerateArray(),
                item => item.GetProperty("trackId").GetGuid() == trackId && item.GetProperty("progressPercentage").GetInt32() > 0);
            Assert.Equal(coursePercentage, reportedTrack.GetProperty("progressPercentage").GetInt32());
            Assert.Equal(completion, reportedTrack.GetProperty("isCompleted").GetBoolean());
        }
    }

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static async Task InitializeDatabaseAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider
            .GetRequiredService<DatabaseInitializer>()
            .InitializeAsync(CancellationToken.None);
    }

    private static async Task SignInAdminAsync(HttpClient client)
    {
        var token = await GetAntiforgeryTokenAsync(client);
        using var response = await SendJsonWithAntiforgeryAsync(
            client,
            HttpMethod.Post,
            "/api/identity/login",
            new { loginIdentifier = "admin-root", password = "AdminPassword123" },
            token);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task SignInParticipantAsync(HttpClient client)
    {
        var token = await GetAntiforgeryTokenAsync(client);
        using var response = await SendJsonWithAntiforgeryAsync(
            client,
            HttpMethod.Post,
            "/api/identity/login",
            new { loginIdentifier = "participant-demo", password = "ParticipantPassword123" },
            token);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/identity/antiforgery");
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<AntiforgeryTokenResponse>();
        Assert.NotNull(token?.RequestToken);
        return token.RequestToken;
    }

    private static async Task<HttpResponseMessage> SendJsonWithAntiforgeryAsync<TRequest>(
        HttpClient client,
        HttpMethod method,
        string path,
        TRequest requestBody,
        string token)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = JsonContent.Create(requestBody)
        };
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }
}
