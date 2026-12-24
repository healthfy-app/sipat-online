using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SipatOnline.Api.Middleware;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Catalog;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// The operator signed in, the videos and themes of the catalog and the requests that the plan tests share.
/// </summary>
public abstract class CompanyPlanScene
{
    /// <summary>The operation working inside a company, as it does from the company's pages.</summary>
    protected static async Task<HttpClient> OperatorInAsync(SipatOnlineApiFactory factory, Guid companyId)
    {
        var client = Client(factory, "ops.localhost");
        await Send(client, HttpMethod.Post, "/api/platform/identity/login", new LoginRequest("platform-operator", "PlatformPassword123"), HttpStatusCode.NoContent);
        client.DefaultRequestHeaders.Add(PlatformCompanyContextMiddleware.HeaderName, companyId.ToString());
        return client;
    }

    protected static object Day(string title, params Guid[] videos) =>
        new { title, date = "2026-11-09", subject = (string?)null, videoIds = videos, gameIds = Array.Empty<Guid>() };

    protected static async Task<Guid> AddVideoAsync(PlatformDbContext db, string title)
    {
        var id = Guid.NewGuid();
        db.PlatformCourseVideos.Add(new PlatformCourseVideoEntity
        {
            Id = id,
            Title = title,
            ContentType = "video/mp4",
            SizeBytes = 16,
            DurationMilliseconds = 5000,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        return id;
    }

    protected static async Task<Guid> AddThemeAsync(PlatformDbContext db, string title, string? description, params Guid[] videoIds)
    {
        var id = Guid.NewGuid();
        db.PlatformCourses.Add(new PlatformCourseEntity
        {
            Id = id,
            Title = title,
            Description = description,
            CreatedAt = DateTimeOffset.UtcNow,
            Status = (int)PlatformCourseStatus.Published
        });
        for (var position = 0; position < videoIds.Length; position++)
            db.PlatformCourseVideoLinks.Add(new PlatformCourseVideoLinkEntity { CourseId = id, VideoId = videoIds[position], Position = position });
        await db.SaveChangesAsync();
        return id;
    }

    protected static HttpClient Client(SipatOnlineApiFactory factory, string host) =>
        factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{host}"),
            AllowAutoRedirect = false
        });

    protected static async Task<JsonElement> Get(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }

    protected static async Task<HttpResponseMessage> Raw(HttpClient client, HttpMethod method, string path, object body)
    {
        // the token is asked without the company the operation is working in: that header goes on the call itself
        const string company = PlatformCompanyContextMiddleware.HeaderName;
        var inCompany = client.DefaultRequestHeaders.TryGetValues(company, out var values) ? values.ToArray() : null;
        if (inCompany is not null) client.DefaultRequestHeaders.Remove(company);
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        if (inCompany is not null) client.DefaultRequestHeaders.Add(company, inCompany);
        var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }

    protected static async Task<JsonElement> Send(HttpClient client, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await Raw(client, method, path, body);
        Assert.True(response.StatusCode == expected, $"{path}: expected {expected}, received {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        if (expected == HttpStatusCode.NoContent) return default;
        var text = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(text)) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
