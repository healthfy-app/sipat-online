using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.IntegrationTests.Learning.Catalog;

/// <summary>
/// The file of a catalog video by a signed link of the storage, or through the API when the storage is not reached,
/// always after the same access checks.
/// </summary>
public sealed class CatalogFileDeliveryApiTests : CatalogPlaybackScene
{
    [DockerFact]
    public async Task Signs_the_storage_link_for_longer_than_the_session()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = SignedLinkFactory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            SignedLinkStorage.LastValidFor = null;
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var playback = await Call(participant, $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/playback", HttpMethod.Post, new { });
            Assert.Equal(SignedLinkStorage.Link.ToString(), playback.GetProperty("url").GetString());
            var expiresAt = playback.GetProperty("expiresAt").GetDateTimeOffset();
            Assert.InRange(expiresAt, DateTimeOffset.UtcNow.AddHours(2).AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(2).AddMinutes(1));
            Assert.Equal(TimeSpan.FromHours(2) + TimeSpan.FromMinutes(10), SignedLinkStorage.LastValidFor);
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Redirects_both_file_routes_to_the_signed_link_after_the_access_checks()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = SignedLinkFactory(postgres.ConnectionString);
        var seed = await Seed(factory, "second-participant");
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            using var media = await participant.GetAsync($"/api/learning/lessons/{seed.LessonId}/media");
            Assert.Equal(HttpStatusCode.Redirect, media.StatusCode);
            Assert.Equal(SignedLinkStorage.Link, media.Headers.Location);

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
                var outsiderId = await db.Users
                    .Where(user => user.EmployeeIdentifier == "second-participant")
                    .Select(user => user.Id).SingleAsync();
                await db.LearningAssignments.Where(item => item.ParticipantId == outsiderId)
                    .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, DateTimeOffset.UtcNow));
            }

            using var outsider = Client(factory);
            await Login(outsider, "second-participant");
            using var refused = await outsider.GetAsync($"/api/learning/lessons/{seed.LessonId}/media");
            Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
            Assert.Null(refused.Headers.Location);

            using var platform = Client(factory, "ops.localhost");
            using var anonymous = await platform.GetAsync($"/api/platform/catalog/videos/{seed.VideoId}/file");
            Assert.NotEqual(HttpStatusCode.Redirect, anonymous.StatusCode);
            Assert.Null(anonymous.Headers.Location);

            await Call(platform, "/api/platform/identity/login", HttpMethod.Post,
                new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);
            using var file = await platform.GetAsync($"/api/platform/catalog/videos/{seed.VideoId}/file");
            Assert.Equal(HttpStatusCode.Redirect, file.StatusCode);
            Assert.Equal(SignedLinkStorage.Link, file.Headers.Location);

            using var unknown = await platform.GetAsync($"/api/platform/catalog/videos/{Guid.NewGuid()}/file");
            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task A_network_that_does_not_reach_the_storage_gets_the_file_through_the_api_after_the_same_checks()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = SignedLinkFactory(postgres.ConnectionString);
        var seed = await Seed(factory, "second-participant");
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");

            // the session names, for each version, the same file through the API
            var playback = await Call(participant, $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/playback", HttpMethod.Post, new { });
            var source = playback.GetProperty("sources")[0];
            Assert.Equal(SignedLinkStorage.Link.ToString(), source.GetProperty("url").GetString());
            Assert.Equal($"/api/learning/lessons/{seed.LessonId}/media?via=server", source.GetProperty("fallbackUrl").GetString());

            // without the word, or with another one, the answer is the link to the storage as always
            foreach (var usual in new[] { "", "?via=", "?via=other", "?via=SERVER" })
            {
                using var link = await participant.GetAsync($"/api/learning/lessons/{seed.LessonId}/media{usual}");
                Assert.Equal(HttpStatusCode.Redirect, link.StatusCode);
                Assert.Equal(SignedLinkStorage.Link, link.Headers.Location);
            }

            using (var file = await participant.GetAsync(source.GetProperty("fallbackUrl").GetString()))
            {
                Assert.Equal(HttpStatusCode.OK, file.StatusCode);
                Assert.Null(file.Headers.Location);
                Assert.Equal(SignedLinkStorage.RelayedBytes, await file.Content.ReadAsByteArrayAsync());
            }

            // a version the video does not have is not there through the API either
            using (var missing = await participant.GetAsync($"/api/learning/lessons/{seed.LessonId}/media?quality=1080p&via=server"))
            {
                Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            }

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
                var outsiderId = await db.Users
                    .Where(user => user.EmployeeIdentifier == "second-participant")
                    .Select(user => user.Id).SingleAsync();
                await db.LearningAssignments.Where(item => item.ParticipantId == outsiderId)
                    .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, DateTimeOffset.UtcNow));
            }

            using var outsider = Client(factory);
            await Login(outsider, "second-participant");
            using (var refused = await outsider.GetAsync($"/api/learning/lessons/{seed.LessonId}/media?via=server"))
            {
                Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
            }

            using var platform = Client(factory, "ops.localhost");
            using (var anonymous = await platform.GetAsync($"/api/platform/catalog/videos/{seed.VideoId}/file?via=server"))
            {
                Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
            }

            await Call(platform, "/api/platform/identity/login", HttpMethod.Post,
                new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);
            using (var preview = await platform.GetAsync($"/api/platform/catalog/videos/{seed.VideoId}/file?via=server"))
            {
                Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
                Assert.Equal(SignedLinkStorage.RelayedBytes, await preview.Content.ReadAsByteArrayAsync());
            }

            using (var unknown = await platform.GetAsync($"/api/platform/catalog/videos/{Guid.NewGuid()}/file?via=server"))
            {
                Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
            }

            // the session tells where the links point, for the app to check that the network reaches it before any video is opened
            var ofParticipant = await participant.GetFromJsonAsync<JsonElement>("/api/identity/session");
            Assert.Equal("https://videos.example.test", ofParticipant.GetProperty("videoStorageOrigin").GetString());
            var ofOperator = await platform.GetFromJsonAsync<JsonElement>("/api/platform/identity/session");
            Assert.Equal("https://videos.example.test", ofOperator.GetProperty("videoStorageOrigin").GetString());
            Assert.Equal("platform-operator", ofOperator.GetProperty("loginIdentifier").GetString());
            Assert.Equal("Operation", ofOperator.GetProperty("level").GetString());
            Assert.True(ofOperator.GetProperty("can").GetProperty("operate").GetBoolean());
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task A_storage_served_by_the_api_has_no_other_address_to_offer()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString);
        var seed = await Seed(factory, hasFhd1080: true);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var playback = await Call(participant, $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/playback", HttpMethod.Post, new { });
            foreach (var source in playback.GetProperty("sources").EnumerateArray())
            {
                Assert.StartsWith("/api/learning/lessons/", source.GetProperty("url").GetString());
                Assert.Equal(JsonValueKind.Null, source.GetProperty("fallbackUrl").ValueKind);
            }

            var session = await participant.GetFromJsonAsync<JsonElement>("/api/identity/session");
            Assert.Equal(JsonValueKind.Null, session.GetProperty("videoStorageOrigin").ValueKind);

            // each version is handed over as itself: the 1080p is always MP4
            using var fhd = await participant.GetAsync($"/api/learning/lessons/{seed.LessonId}/media?quality=1080p&via=server");
            Assert.Equal(HttpStatusCode.OK, fhd.StatusCode);
            Assert.Equal("video/mp4", fhd.Content.Headers.ContentType?.MediaType);
            Assert.Equal(Fhd1080Bytes, await fhd.Content.ReadAsByteArrayAsync());
        }
        finally { await Cleanup(factory, seed); }
    }

    private static WebApplicationFactory<Program> SignedLinkFactory(string connectionString) =>
        CatalogFactory(connectionString).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IPlatformCourseVideoStorage>();
            services.AddSingleton<IPlatformCourseVideoStorage, SignedLinkStorage>();
        }));

    /// <summary>Pretends to be a storage with signed links; the file itself is never served.</summary>
    private sealed class SignedLinkStorage : IPlatformCourseVideoStorage
    {
        public static readonly Uri Link = new("https://videos.example.test/signed?X-Amz-Signature=abc");
        public static TimeSpan? LastValidFor { get; set; }

        public Task<SipatOnline.BuildingBlocks.Domain.Result<StoredPlatformVideo>> SaveAsync(
            Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken) =>
            Task.FromResult(SipatOnline.BuildingBlocks.Domain.Result<StoredPlatformVideo>.Success(
                new StoredPlatformVideo(contentType, declaredSize)));

        public Task<Stream?> OpenReadAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken) =>
            Task.FromResult<Stream?>(new MemoryStream());

        public Task<VideoByteRange?> OpenRangeAsync(
            Guid videoId, VideoRendition rendition, long? from, long? to, CancellationToken cancellationToken) =>
            Task.FromResult<VideoByteRange?>(new VideoByteRange(new MemoryStream(RelayedBytes), 0, RelayedBytes.Length - 1, RelayedBytes.Length));

        public static readonly byte[] RelayedBytes = [1, 2, 3, 4, 5, 6, 7, 8];

        public Uri? PlaybackOrigin => new("https://videos.example.test");

        public Task SaveRenditionAsync(
            Guid videoId, VideoRendition rendition, string filePath, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<Uri?> GetPlaybackUrlAsync(
            Guid videoId, VideoRendition rendition, TimeSpan validFor, CancellationToken cancellationToken) =>
            Task.FromResult<Uri?>(RememberLink(validFor));

        private static Uri RememberLink(TimeSpan validFor)
        {
            LastValidFor = validFor;
            return Link;
        }

        public Task DeleteAsync(Guid videoId, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
