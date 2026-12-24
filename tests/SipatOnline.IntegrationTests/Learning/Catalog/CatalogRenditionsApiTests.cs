using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Catalog;

/// <summary>
/// Which renditions of a catalog video a participant is offered, and how each one is named and signed.
/// </summary>
public sealed class CatalogRenditionsApiTests : CatalogPlaybackScene
{
    [DockerFact]
    public async Task Plays_a_catalog_video_outside_the_development_provider()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var playback = await Call(participant, $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/playback", HttpMethod.Post, new { });
            Assert.False(playback.GetProperty("isDevelopmentDemo").GetBoolean());
            Assert.Equal($"/api/learning/lessons/{seed.LessonId}/media", playback.GetProperty("url").GetString());
            var expiresAt = playback.GetProperty("expiresAt").GetDateTimeOffset();
            Assert.InRange(expiresAt, DateTimeOffset.UtcNow.AddHours(2).AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(2).AddMinutes(1));
            using var request = new HttpRequestMessage(HttpMethod.Get, playback.GetProperty("url").GetString());
            request.Headers.Range = new RangeHeaderValue(0, 7);
            using var media = await participant.SendAsync(request);
            Assert.Equal(HttpStatusCode.PartialContent, media.StatusCode);
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Offers_both_renditions_when_the_video_has_480p()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString);
        var seed = await Seed(factory, hasSd480: true);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var playback = await Call(participant, $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/playback", HttpMethod.Post, new { });
            var sources = playback.GetProperty("sources").EnumerateArray().ToArray();
            Assert.Equal(2, sources.Length);
            Assert.Equal($"/api/learning/lessons/{seed.LessonId}/media", sources[0].GetProperty("url").GetString());
            Assert.Equal("720p", sources[0].GetProperty("quality").GetString());
            Assert.Equal($"/api/learning/lessons/{seed.LessonId}/media?quality=480p", sources[1].GetProperty("url").GetString());
            Assert.Equal("480p", sources[1].GetProperty("quality").GetString());
            Assert.Equal(sources[0].GetProperty("url").GetString(), playback.GetProperty("url").GetString());
            using var sd = await participant.GetAsync(sources[1].GetProperty("url").GetString());
            Assert.Equal(HttpStatusCode.OK, sd.StatusCode);
            Assert.Equal(Sd480Bytes, await sd.Content.ReadAsByteArrayAsync());
            using var hd = await participant.GetAsync(sources[0].GetProperty("url").GetString());
            Assert.Equal(HttpStatusCode.OK, hd.StatusCode);
            Assert.Equal(VideoBytes, await hd.Content.ReadAsByteArrayAsync());
            using var request = new HttpRequestMessage(HttpMethod.Get, sources[1].GetProperty("url").GetString());
            request.Headers.Range = new RangeHeaderValue(0, 7);
            using var ranged = await participant.SendAsync(request);
            Assert.Equal(HttpStatusCode.PartialContent, ranged.StatusCode);
            Assert.Equal(Sd480Bytes[..8], await ranged.Content.ReadAsByteArrayAsync());
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Offers_1080p_first_then_720p_for_a_new_upload()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString);
        var seed = await Seed(factory, hasFhd1080: true, webm: true);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var playback = await Call(participant, $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/playback", HttpMethod.Post, new { });
            var sources = playback.GetProperty("sources").EnumerateArray().ToArray();
            Assert.Equal(["1080p", "720p"], sources.Select(source => source.GetProperty("quality").GetString()));
            Assert.Equal($"/api/learning/lessons/{seed.LessonId}/media?quality=1080p", sources[0].GetProperty("url").GetString());
            // The session's main url stays the 720p, the file every video has.
            Assert.Equal($"/api/learning/lessons/{seed.LessonId}/media", playback.GetProperty("url").GetString());
            using var fhd = await participant.GetAsync(sources[0].GetProperty("url").GetString());
            Assert.Equal(HttpStatusCode.OK, fhd.StatusCode);
            Assert.Equal("video/mp4", fhd.Content.Headers.ContentType?.MediaType);
            Assert.Equal(Fhd1080Bytes, await fhd.Content.ReadAsByteArrayAsync());
            using var missing = await participant.GetAsync($"/api/learning/lessons/{seed.LessonId}/media?quality=480p");
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Offers_a_single_source_for_older_videos()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var playback = await Call(participant, $"/api/learning/tracks/{seed.TrackId}/lessons/{seed.LessonId}/playback", HttpMethod.Post, new { });
            var sources = playback.GetProperty("sources").EnumerateArray().ToArray();
            Assert.Single(sources);
            Assert.Equal(playback.GetProperty("url").GetString(), sources[0].GetProperty("url").GetString());
            Assert.Equal(JsonValueKind.Null, sources[0].GetProperty("quality").ValueKind);
            using var missing = await participant.GetAsync($"/api/learning/lessons/{seed.LessonId}/media?quality=480p");
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Serves_the_480p_as_mp4_whatever_the_stored_type_of_the_video()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString);
        var seed = await Seed(factory, hasSd480: true, webm: true);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            using var hd = await participant.GetAsync($"/api/learning/lessons/{seed.LessonId}/media");
            Assert.Equal("video/webm", hd.Content.Headers.ContentType?.MediaType);
            using var sd = await participant.GetAsync($"/api/learning/lessons/{seed.LessonId}/media?quality=480p");
            Assert.Equal("video/mp4", sd.Content.Headers.ContentType?.MediaType);
        }
        finally { await Cleanup(factory, seed); }
    }

    [DockerFact]
    public async Task Signs_each_rendition_with_its_own_key_in_the_r2_storage()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var minio = await MinioFixture.StartAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString).WithWebHostBuilder(builder =>
        {
            foreach (var (name, value) in minio.ApiSettings) builder.UseSetting(name, value);
        });
        var withBoth = await Seed(factory, hasSd480: true);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var playback = await Call(participant, $"/api/learning/tracks/{withBoth.TrackId}/lessons/{withBoth.LessonId}/playback", HttpMethod.Post, new { });
            var sources = playback.GetProperty("sources").EnumerateArray().ToArray();
            Assert.Equal(["720p", "480p"], sources.Select(source => source.GetProperty("quality").GetString()));

            // With signed links the session carries the storage links themselves, one per rendition.
            var hdUrl = new Uri(sources[0].GetProperty("url").GetString()!);
            var sdUrl = new Uri(sources[1].GetProperty("url").GetString()!);
            Assert.EndsWith($"/videos/{withBoth.VideoId:N}/720p.mp4", hdUrl.AbsolutePath);
            Assert.EndsWith($"/videos/{withBoth.VideoId:N}/480p.mp4", sdUrl.AbsolutePath);
            Assert.Contains("X-Amz-Signature=", hdUrl.Query);
            Assert.Contains("X-Amz-Signature=", sdUrl.Query);
            Assert.Equal(sources[0].GetProperty("url").GetString(), playback.GetProperty("url").GetString());
        }
        finally { await Cleanup(factory, withBoth); }

        var onlyHd = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var playback = await Call(participant, $"/api/learning/tracks/{onlyHd.TrackId}/lessons/{onlyHd.LessonId}/playback", HttpMethod.Post, new { });
            var sources = playback.GetProperty("sources").EnumerateArray().ToArray();
            Assert.Single(sources);
            using var missing = await participant.GetAsync($"/api/learning/lessons/{onlyHd.LessonId}/media?quality=480p");
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        }
        finally { await Cleanup(factory, onlyHd); }

        var full = await Seed(factory, hasFhd1080: true);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var playback = await Call(participant, $"/api/learning/tracks/{full.TrackId}/lessons/{full.LessonId}/playback", HttpMethod.Post, new { });
            var sources = playback.GetProperty("sources").EnumerateArray().ToArray();
            Assert.Equal(["1080p", "720p"], sources.Select(source => source.GetProperty("quality").GetString()));
            Assert.EndsWith($"/videos/{full.VideoId:N}/1080p.mp4", new Uri(sources[0].GetProperty("url").GetString()!).AbsolutePath);
            Assert.EndsWith($"/videos/{full.VideoId:N}/720p.mp4", new Uri(sources[1].GetProperty("url").GetString()!).AbsolutePath);
        }
        finally { await Cleanup(factory, full); }
    }
}
