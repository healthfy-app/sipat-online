using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// The first video of a training, the sign-in and the requests that the comment tests share.
/// </summary>
public abstract class VideoCommentScene
{
    protected static async Task<(Guid TrackId, Guid LessonId)> FirstLessonAsync(SipatOnlineApiFactory factory, Guid training)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var track = await db.LearningTracks.AsNoTracking().Where(item => item.SipatEventId == training).OrderBy(item => item.DayPosition).FirstAsync();
        var lesson = await db.LearningLessons.AsNoTracking().Where(item => item.RevisionId == track.CurrentRevisionId).OrderBy(item => item.Position).FirstAsync();
        return (track.Id, lesson.Id);
    }

    protected static async Task<HttpClient> SignInAsync(SipatOnlineApiFactory factory, string login, string password = "SenhaInicial123", string host = "integration-test.localhost")
    {
        var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"https://{host}"),
            AllowAutoRedirect = false
        });
        await SendAsync(client, host == "ops.localhost" ? "/api/platform/identity/login" : "/api/identity/login",
            new LoginRequest(login, password), expected: HttpStatusCode.NoContent);
        return client;
    }

    protected static async Task<JsonElement> GetAsync(HttpClient client, string path, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await client.GetAsync(path);
        return await ReadAsync(response, expected);
    }

    protected static async Task<JsonElement> SendAsync(HttpClient client, string path, object body, HttpMethod? method = null, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        // the operation calls a company's routes saying which company it is in
        if (client.BaseAddress!.Host == "ops.localhost" && path.StartsWith("/api/admin/", StringComparison.Ordinal))
            request.Headers.Add("X-Sipat-Company", SipatOnlineApiFactory.DefaultTenantId.ToString("D"));
        using var response = await client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    protected static async Task<string?> CodeAsync(HttpClient client, string path, object body, HttpStatusCode expected) =>
        (await SendAsync(client, path, body, expected: expected)).GetProperty("code").GetString();

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
