using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Participation;

/// <summary>
/// Cedro, open for ten days more, with a training that ended yesterday: its participant no longer has it in the list, and
/// opening, playing or saving anything of it is refused with <c>sipat.training_ended</c>. Without a term, nothing changes.
/// </summary>
public sealed class EndedTrainingLearnerTests
{
    private const string EndedCode = "sipat.training_ended";

    private static DateOnly Today => Brasilia.Today(TimeProvider.System);

    // its last day was yesterday in Brasília: the panel saves the UTC midnight of today, and it is over since the Brasília midnight
    private static DateTimeOffset EndedAt => new(Today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    [DockerFact]
    public async Task Ended_training_leaves_the_participant_s_reach()
    {
        await using var cedro = await Cedro.StartAsync(withTerm: true);
        using var ana = await cedro.SignInAsync("ana");
        var day = $"/api/learning/tracks/{cedro.TrackId}";
        var lesson = $"{day}/lessons/{cedro.LessonId}";
        var range = new { sessionId = Guid.NewGuid(), startMilliseconds = 0, endMilliseconds = 1000, positionMilliseconds = 1000 };

        Assert.DoesNotContain(cedro.TrackId, Ids(await ReadAsync(ana, HttpMethod.Get, "/api/learning/tracks")));
        Assert.DoesNotContain(cedro.TrackId, Ids((await ReadAsync(ana, HttpMethod.Get, "/api/learning/home")).GetProperty("tracks")));
        foreach (var refused in new[]
        {
            await ReadAsync(ana, HttpMethod.Get, day, expected: HttpStatusCode.Forbidden),
            await ReadAsync(ana, HttpMethod.Post, $"{lesson}/playback", new { }, HttpStatusCode.Forbidden),
            await ReadAsync(ana, HttpMethod.Put, $"{lesson}/position", new { positionMilliseconds = 1000 }, HttpStatusCode.Forbidden),
            await ReadAsync(ana, HttpMethod.Post, $"{lesson}/ranges", range, HttpStatusCode.Forbidden),
            await ReadAsync(ana, HttpMethod.Get, $"{day}/activities", expected: HttpStatusCode.Forbidden),
            await ReadAsync(ana, HttpMethod.Put, $"{day}/activities/placement-0/outcome", new { outcome = "completed" }, HttpStatusCode.Forbidden),
            await ReadAsync(ana, HttpMethod.Put, $"{day}/activities/placement-0/reaction", new { liked = true }, HttpStatusCode.Forbidden),
        })
        {
            Assert.Equal(EndedCode, refused.GetProperty("code").GetString());
        }
    }

    [DockerFact]
    public async Task Without_a_term_an_ended_training_answers_as_before()
    {
        await using var cedro = await Cedro.StartAsync(withTerm: false);
        using var ana = await cedro.SignInAsync("ana");
        var day = $"/api/learning/tracks/{cedro.TrackId}";
        var lesson = $"{day}/lessons/{cedro.LessonId}";

        Assert.Contains(cedro.TrackId, Ids(await ReadAsync(ana, HttpMethod.Get, "/api/learning/tracks")));
        Assert.Equal(cedro.TrackId, (await ReadAsync(ana, HttpMethod.Get, day)).GetProperty("track").GetProperty("id").GetGuid());
        var saved = await ReadAsync(ana, HttpMethod.Put, $"{lesson}/position", new { positionMilliseconds = 1000 });
        Assert.Equal(1000, saved.GetProperty("lastPlaybackPositionMilliseconds").GetInt64());
        await ReadAsync(ana, HttpMethod.Get, $"{day}/activities");
        // the playback is not refused for the end; what the test server's video gives back is not this test's concern
        using var playback = await SendAsync(ana, HttpMethod.Post, $"{lesson}/playback", new { });
        Assert.NotEqual(HttpStatusCode.Forbidden, playback.StatusCode);
    }

    private static Guid[] Ids(JsonElement tracks) =>
        tracks.EnumerateArray().Select(track => track.GetProperty("id").GetGuid()).ToArray();

    private static async Task<JsonElement> ReadAsync(
        HttpClient client, HttpMethod method, string path, object? body = null, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await SendAsync(client, method, path, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{method} {path}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    /// <summary>A request as the page sends it: a write carries the antiforgery token.</summary>
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, path);
        if (method != HttpMethod.Get)
        {
            var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
            request.Headers.Add("X-CSRF-TOKEN", token);
            request.Content = JsonContent.Create(body ?? new { });
        }

        return await client.SendAsync(request);
    }

    /// <summary>Cedro on the test server, with a training of one day, delivered to Ana, that ended yesterday.</summary>
    private sealed class Cedro : IAsyncDisposable
    {
        private Cedro(TrainingAudienceScenario host, TrainingAudienceScenario company, Guid trackId, Guid lessonId)
        {
            Host = host;
            Company = company;
            TrackId = trackId;
            LessonId = lessonId;
        }

        /// <summary>The company the server starts with; it owns the server and the database.</summary>
        public TrainingAudienceScenario Host { get; }

        /// <summary>Cedro, with its administrator signed in.</summary>
        public TrainingAudienceScenario Company { get; }

        public Guid TrackId { get; }

        public Guid LessonId { get; }

        public static async Task<Cedro> StartAsync(bool withTerm)
        {
            var host = await TrainingAudienceScenario.StartAsync();
            var company = await host.OtherCompanyAsync("cedro", "Empresa Cedro");
            await company.PersonAsync("ana");
            // delivered while it runs, then moved to have ended yesterday
            var training = await company.TrainingAsync("SIPAT de ontem", days: 1);
            await company.LaunchAsync(training);
            var (track, lesson) = await company.FirstLessonAsync(training);
            await using (var scope = host.Factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
                await db.SipatEvents.Where(item => item.Id == training).ExecuteUpdateAsync(set => set
                    .SetProperty(item => item.StartsAt, EndedAt.AddDays(-3))
                    .SetProperty(item => item.EndsAt, EndedAt));
            }

            if (withTerm)
            {
                using var operation = await host.OperationAsync();
                await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"/api/platform/companies/{company.TenantId:D}/access",
                    new { accessUntil = Today.AddDays(10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), reason = "teste" });
            }

            return new Cedro(host, company, track, lesson);
        }

        /// <summary>The participant, signed in at Cedro's address.</summary>
        public async Task<HttpClient> SignInAsync(string login)
        {
            var client = Host.Factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://cedro.localhost"),
                AllowAutoRedirect = false
            });
            await ReadAsync(client, HttpMethod.Post, "/api/identity/login", new LoginRequest(login, "SenhaInicial123"), HttpStatusCode.NoContent);
            return client;
        }

        public async ValueTask DisposeAsync()
        {
            await Company.DisposeAsync();
            await Host.DisposeAsync();
        }
    }
}
