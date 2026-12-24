using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Endpoints.Catalog;

namespace SipatOnline.IntegrationTests.Learning.Catalog;

/// <summary>
/// The operator of the platform on the catalog of courses and videos: the requests and seeds that its tests share.
/// </summary>
public abstract class PlatformCatalogScene
{
    protected const string Host = "ops.localhost";

    /// <summary>Everything of the training in one lesson, in this order.</summary>
    protected static SetPlatformCourseStructureRequest OneLesson(params Guid[] videoIds) =>
        new([new CourseLessonRequest(null, "Aula 1", null, [.. videoIds.Select(videoId => new CourseLessonVideoRequest(videoId, null))])]);

    protected static async Task<Guid> SeedVideoAsync(SipatOnlineApiFactory factory, string title)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var video = new PlatformCourseVideoEntity
        {
            Id = Guid.NewGuid(),
            Title = title,
            ContentType = "video/mp4",
            SizeBytes = 1024,
            DurationMilliseconds = 60_000,
            CreatedAt = DateTimeOffset.UtcNow
        };
        dbContext.PlatformCourseVideos.Add(video);
        await dbContext.SaveChangesAsync();
        return video.Id;
    }

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    protected static async Task<HttpResponseMessage> SendAsync<TRequest>(
        HttpClient client,
        HttpMethod method,
        string path,
        TRequest? body)
    {
        using var tokenResponse = await client.GetAsync($"https://{Host}/api/identity/antiforgery");
        tokenResponse.EnsureSuccessStatusCode();
        var token = await tokenResponse.Content.ReadFromJsonAsync<AntiforgeryTokenResponse>();
        Assert.NotNull(token?.RequestToken);

        using var request = new HttpRequestMessage(method, $"https://{Host}{path}")
        {
            Content = body is null ? null : JsonContent.Create(body)
        };
        request.Headers.Add("X-CSRF-TOKEN", token.RequestToken);
        return await client.SendAsync(request);
    }
}
