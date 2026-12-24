using System.Net;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Catalog;

/// <summary>
/// The API hands a video over in the stretch the player asks for.
/// </summary>
public sealed class CatalogFileRangeApiTests : CatalogPlaybackScene
{
    [DockerFact]
    public async Task Hands_the_file_over_in_the_stretch_the_player_asks_for()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = CatalogFactory(postgres.ConnectionString);
        var seed = await Seed(factory);
        try
        {
            using var participant = Client(factory);
            await Login(participant, "participant-demo");
            var media = $"/api/learning/lessons/{seed.LessonId}/media?via=server";

            using (var whole = await participant.GetAsync(media))
            {
                Assert.Equal(HttpStatusCode.OK, whole.StatusCode);
                Assert.Equal("bytes", whole.Headers.AcceptRanges.Single());
                Assert.Equal(VideoBytes.Length, whole.Content.Headers.ContentLength);
                Assert.Equal("video/mp4", whole.Content.Headers.ContentType?.MediaType);
                Assert.Equal("no", whole.Headers.GetValues("X-Accel-Buffering").Single());
                Assert.Equal("storage", whole.Headers.GetValues("X-Video-Source").Single());
                Assert.True(whole.Headers.CacheControl is { NoStore: true, Private: true });
                Assert.Equal(VideoBytes, await whole.Content.ReadAsByteArrayAsync());
            }

            using (var middle = await Ranged(participant, media, "bytes=10-13"))
            {
                Assert.Equal(HttpStatusCode.PartialContent, middle.StatusCode);
                Assert.Equal("bytes 10-13/16", middle.Content.Headers.ContentRange?.ToString());
                Assert.Equal(VideoBytes[10..14], await middle.Content.ReadAsByteArrayAsync());
            }

            // how a player asks for "from here on", and the first thing an iPhone asks ("bytes=0-1")
            using (var onwards = await Ranged(participant, media, "bytes=10-"))
            {
                Assert.Equal(HttpStatusCode.PartialContent, onwards.StatusCode);
                Assert.Equal("bytes 10-15/16", onwards.Content.Headers.ContentRange?.ToString());
                Assert.Equal(VideoBytes[10..], await onwards.Content.ReadAsByteArrayAsync());
            }

            using (var probe = await Ranged(participant, media, "bytes=0-1"))
            {
                Assert.Equal(HttpStatusCode.PartialContent, probe.StatusCode);
                Assert.Equal("bytes 0-1/16", probe.Content.Headers.ContentRange?.ToString());
                Assert.Equal(VideoBytes[..2], await probe.Content.ReadAsByteArrayAsync());
            }

            using (var beyondTheEnd = await Ranged(participant, media, "bytes=10-5000"))
            {
                Assert.Equal(HttpStatusCode.PartialContent, beyondTheEnd.StatusCode);
                Assert.Equal("bytes 10-15/16", beyondTheEnd.Content.Headers.ContentRange?.ToString());
            }

            using (var afterTheEnd = await Ranged(participant, media, "bytes=16-"))
            {
                Assert.Equal(HttpStatusCode.RequestedRangeNotSatisfiable, afterTheEnd.StatusCode);
                Assert.Equal("bytes */16", afterTheEnd.Content.Headers.ContentRange?.ToString());
            }

            // the forms no player uses get the whole file, which every player accepts
            foreach (var unusual in new[] { "bytes=-5", "bytes=0-1,5-6", "items=0-3" })
            {
                using var answer = await Ranged(participant, media, unusual);
                Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
                Assert.Equal(VideoBytes, await answer.Content.ReadAsByteArrayAsync());
            }
        }
        finally { await Cleanup(factory, seed); }
    }

    private static async Task<HttpResponseMessage> Ranged(HttpClient client, string path, string range)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        Assert.True(request.Headers.TryAddWithoutValidation("Range", range));
        return await client.SendAsync(request);
    }
}
