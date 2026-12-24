using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>What the tests of the catalog ask of the API, and how they read its answers.</summary>
internal static class CatalogCalls
{
    public const string Catalog = "/api/platform/catalog";

    /// <summary>A change to the catalog, by the operation.</summary>
    public static Task<JsonElement> Send(HttpClient operation, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK) =>
        TrainingAudienceScenario.SendAs(operation, method, $"{Catalog}/{path}", body, expected);

    /// <summary>A file in a form, with the antiforgery token.</summary>
    public static async Task<JsonElement> SendFile(
        HttpClient client, HttpMethod method, string path, string field, byte[] content, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        using var request = new HttpRequestMessage(method, path) { Content = new MultipartFormDataContent { { file, field, "foto.png" } } };
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        return await Read(response, path, expected);
    }

    public static async Task<JsonElement> Get(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return await Read(response, path, HttpStatusCode.OK);
    }

    public static async Task<HttpStatusCode> StatusOf(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return response.StatusCode;
    }

    /// <summary>What a refusal says: its code is the title of the answer, and its words the detail the page shows.</summary>
    public static void AssertRefused(JsonElement answer, string code, string message) =>
        Assert.Equal((code, message), (answer.GetProperty("title").GetString(), answer.GetProperty("detail").GetString()));

    public static Guid Id(JsonElement item) => item.GetProperty("id").GetGuid();

    /// <summary>A list of links (each owner and what is on it) as pairs, in a fixed order.</summary>
    public static async Task<(Guid Owner, Guid Linked)[]> Pairs(HttpClient client, string path, string owner, string linked) =>
        Sorted((await Get(client, $"{Catalog}/{path}")).EnumerateArray()
            .SelectMany(item => TrainingAudienceScenario.Ids(item, linked).Select(id => (item.GetProperty(owner).GetGuid(), id))).ToArray());

    /// <summary>The videos a company sees in its catalog.</summary>
    public static async Task<Guid[]> VideosOf(TrainingAudienceScenario company) =>
        Sorted((await company.Get("/api/admin/sipat-catalog")).GetProperty("videos").EnumerateArray().Select(item => Id(item.GetProperty("video"))).ToArray());

    public static T[] Sorted<T>(params T[] items) => [.. items.Order()];

    /// <summary>A video of the library, ready; with an owner, sent by that company.</summary>
    public static Task<Guid> AddVideoAsync(TrainingAudienceScenario scenario, Guid? owner = null) => QueryAsync(scenario, async db =>
    {
        var video = new PlatformCourseVideoEntity
        {
            Id = Guid.NewGuid(),
            Title = "Ergonomia",
            ContentType = "video/mp4",
            SizeBytes = 16,
            DurationMilliseconds = 5000,
            CreatedAt = DateTimeOffset.UtcNow,
            OwnerTenantId = owner
        };
        db.PlatformCourseVideos.Add(video);
        await db.SaveChangesAsync();
        return video.Id;
    });

    /// <summary>The content of a training, as the editor names it.</summary>
    public static Task<Guid> CourseOfAsync(TrainingAudienceScenario scenario, Guid sipat) =>
        QueryAsync(scenario, db => db.SipatEvents.Where(item => item.Id == sipat).Select(item => item.CourseId).SingleAsync());

    public static async Task<T> QueryAsync<T>(TrainingAudienceScenario scenario, Func<PlatformDbContext, Task<T>> query)
    {
        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<PlatformDbContext>());
    }

    private static async Task<JsonElement> Read(HttpResponseMessage response, string path, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{path}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
