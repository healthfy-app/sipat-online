using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Lessons;

namespace SipatOnline.IntegrationTests.Learning.Programs;

/// <summary>
/// A training whose days open each on its own date: what has not come yet is out of the participant's reach, by the
/// screen and by the address of anything in it; what is behind stays open; and nothing anyone did is lost.
/// </summary>
public sealed class DayOpeningApiTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-3)).DateTime);

    [DockerFact]
    public async Task EachDay_OpensOnItsDate_AndNothingOfALaterOneIsReached()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await scenario.PersonAsync("ana");
        var training = await scenario.TrainingAsync("SIPAT", days: 3);
        var days = await DatedAsync(scenario, training, Today.AddDays(-1), Today, Today.AddDays(1));
        await SaveAsync(scenario, training, days, opensByDay: true);
        await scenario.LaunchAsync(training);
        Assert.True((await SummaryAsync(scenario, training)).GetProperty("opensByDay").GetBoolean());
        using var ana = await SignInAsync(scenario.Factory, "ana");

        // yesterday's day and today's are open; tomorrow's is there by its name and date only
        var home = await GetAsync(ana, "/api/learning/home");
        var tracks = home.GetProperty("tracks").EnumerateArray().OrderBy(track => track.GetProperty("dayPosition").GetInt32()).ToArray();
        Assert.Equal([false, false, true], tracks.Select(track => track.GetProperty("isLocked").GetBoolean()));
        Assert.Equal($"{Today.AddDays(1):yyyy-MM-dd}", tracks[2].GetProperty("opensOn").GetString());
        Assert.Equal("Dia 3", tracks[2].GetProperty("dayTitle").GetString());
        var lessons = home.GetProperty("experiences").EnumerateArray()
            .ToDictionary(item => item.GetProperty("track").GetProperty("id").GetGuid(), item => item.GetProperty("lessons").GetArrayLength());
        Assert.Equal([1, 1, 0], tracks.Select(track => lessons[track.GetProperty("id").GetGuid()]));
        Assert.Equal([false, false, true], (await GetAsync(ana, "/api/learning/tracks")).EnumerateArray()
            .OrderBy(track => track.GetProperty("dayPosition").GetInt32()).Select(track => track.GetProperty("isLocked").GetBoolean()));

        // the address of the day, or of anything in it, leads nowhere before its date
        var (closed, video) = await LessonAsync(scenario.Factory, training, day: 3);
        var day = $"/api/learning/tracks/{closed}";
        var page = await GetAsync(ana, day);
        Assert.True(page.GetProperty("track").GetProperty("isLocked").GetBoolean());
        Assert.Empty(page.GetProperty("lessons").EnumerateArray());
        var position = new { positionMilliseconds = 1000 };
        var range = new { sessionId = Guid.NewGuid(), startMilliseconds = 0, endMilliseconds = 1000, positionMilliseconds = 1000 };
        foreach (var refused in new[]
        {
            await SendAsync(ana, HttpMethod.Post, $"{day}/lessons/{video}/playback", new { }, HttpStatusCode.Conflict),
            await SendAsync(ana, HttpMethod.Put, $"{day}/lessons/{video}/position", position, HttpStatusCode.Conflict),
            await SendAsync(ana, HttpMethod.Post, $"{day}/lessons/{video}/ranges", range, HttpStatusCode.Conflict),
            await GetAsync(ana, $"{day}/activities", HttpStatusCode.Conflict),
            await SendAsync(ana, HttpMethod.Put, $"{day}/activities/placement-0/outcome", new { outcome = "completed" }, HttpStatusCode.Conflict),
            await SendAsync(ana, HttpMethod.Put, $"{day}/activities/placement-0/reaction", new { liked = true }, HttpStatusCode.Conflict),
        })
        {
            Assert.Equal("learning.day_closed", refused.GetProperty("code").GetString());
            Assert.Contains($"{Today.AddDays(1):dd'/'MM'/'yyyy}", refused.GetProperty("detail").GetString());
        }
        await GetAsync(ana, $"/api/learning/lessons/{video}/media", HttpStatusCode.NotFound);
        await GetAsync(ana, $"/api/learning/lessons/{video}/thumbnail", HttpStatusCode.NotFound);
        await GetAsync(ana, $"{day}/lessons/{video}/comments", HttpStatusCode.NotFound);
        await SendAsync(ana, HttpMethod.Post, $"{day}/lessons/{video}/comments", new { text = "Cheguei antes" }, HttpStatusCode.NotFound);
        await SendAsync(ana, HttpMethod.Put, $"{day}/lessons/{video}/like", new { liked = true }, HttpStatusCode.NotFound);

        Assert.False(await HasMediaAsync(scenario.Factory, "ana", video));

        // who missed yesterday goes to it today, or straight to today's: only the date holds a day
        foreach (var number in new[] { 2, 1 })
        {
            var (open, watched) = await LessonAsync(scenario.Factory, training, number);
            var lesson = $"/api/learning/tracks/{open}/lessons/{watched}";
            await SendAsync(ana, HttpMethod.Put, $"{lesson}/position", position);
            await GetAsync(ana, $"/api/learning/tracks/{open}/activities");
            await SendAsync(ana, HttpMethod.Put, $"{lesson}/like", new { liked = true });
            await SendAsync(ana, HttpMethod.Post, $"{lesson}/comments", new { text = $"Gostei do dia {number}" });
            Assert.True(await HasMediaAsync(scenario.Factory, "ana", watched));
        }

        // a screen that does not know of the choice leaves it as it is
        await SaveAsync(scenario, training, days, opensByDay: null);
        Assert.True((await SummaryAsync(scenario, training)).GetProperty("opensByDay").GetBoolean());
        // a copy has no dates yet, and opens as the training it came from
        var copy = (await scenario.Send(HttpMethod.Post, "/api/admin/sipats",
            new { title = "Cópia", description = (string?)null, startsAt = DateTimeOffset.UtcNow, endsAt = DateTimeOffset.UtcNow.AddDays(1) }, HttpStatusCode.Created)).GetProperty("id").GetGuid();
        await scenario.Send(HttpMethod.Post, $"/api/admin/sipats/{copy}/plan/copy-from/{training}", new { });
        Assert.True((await SummaryAsync(scenario, copy)).GetProperty("opensByDay").GetBoolean());
        // and does not go live before its days have the dates they open on
        var undated = await scenario.Send(HttpMethod.Post, $"/api/admin/sipats/{copy}/plan/launch", new { }, HttpStatusCode.BadRequest);
        Assert.Equal("sipat.day_undated", undated.GetProperty("code").GetString());

        // the date of a day changes: it opens with the participants updated
        days = await DatedAsync(scenario, training, Today.AddDays(-1), Today, Today);
        await SaveAsync(scenario, training, days, opensByDay: true);
        await scenario.LaunchAsync(training);
        await SendAsync(ana, HttpMethod.Put, $"{day}/lessons/{video}/position", position);

        // closed again after someone began it: what they did is kept, for them and in the company's reports
        days = await DatedAsync(scenario, training, Today.AddDays(-1), Today, Today.AddDays(1));
        await SaveAsync(scenario, training, days, opensByDay: true);
        await scenario.LaunchAsync(training);
        await SendAsync(ana, HttpMethod.Put, $"{day}/lessons/{video}/position", position, HttpStatusCode.Conflict);
        var report = await scenario.Get($"/api/admin/learning/participants/{await PersonAsync(scenario.Factory, "ana")}/report");
        Assert.All(report.GetProperty("tracks").EnumerateArray(), item => Assert.Single(item.GetProperty("lessons").EnumerateArray()));

        // all of them at once, as every training was before
        await SaveAsync(scenario, training, days, opensByDay: false);
        await scenario.LaunchAsync(training);
        Assert.All((await GetAsync(ana, "/api/learning/tracks")).EnumerateArray(), track => Assert.False(track.GetProperty("isLocked").GetBoolean()));
        var back = await SendAsync(ana, HttpMethod.Put, $"{day}/lessons/{video}/position", new { positionMilliseconds = 2000 });
        Assert.Equal(2000, back.GetProperty("lastPlaybackPositionMilliseconds").GetInt64());
    }

    [DockerFact]
    public async Task TheLongestSloganADayTakes_ReachesTheParticipantWhole()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await scenario.PersonAsync("ana");
        var training = await scenario.TrainingAsync("SIPAT", days: 1);
        var day = Assert.Single((await scenario.Get($"/api/admin/sipats/{training}/plan")).EnumerateArray());
        var slogan = new string('á', SipatOnline.Learning.Domain.Programs.ProgramLimits.MaximumDayTitleLength);
        await scenario.Send(HttpMethod.Put, $"/api/admin/sipats/{training}/plan", new
        {
            days = new[] { new { id = day.GetProperty("id").GetGuid(), title = slogan, date = $"{Today:yyyy-MM-dd}", videoIds = TrainingAudienceScenario.Ids(day, "videoIds"), gameIds = Array.Empty<Guid>() } }
        });
        await scenario.LaunchAsync(training);
        using var ana = await SignInAsync(scenario.Factory, "ana");
        Assert.Equal(slogan, Assert.Single((await GetAsync(ana, "/api/learning/tracks")).EnumerateArray()).GetProperty("dayTitle").GetString());
    }

    /// <summary>The days of the training as they are saved, with these dates.</summary>
    private static async Task<object[]> DatedAsync(TrainingAudienceScenario scenario, Guid training, params DateOnly[] dates) =>
        (await scenario.Get($"/api/admin/sipats/{training}/plan")).EnumerateArray().Select((day, index) => (object)new
        {
            id = day.GetProperty("id").GetGuid(),
            title = day.GetProperty("title").GetString(),
            date = $"{dates[index]:yyyy-MM-dd}",
            subject = (string?)null,
            videoIds = TrainingAudienceScenario.Ids(day, "videoIds"),
            gameIds = Array.Empty<Guid>()
        }).ToArray();

    private static Task<JsonElement> SaveAsync(TrainingAudienceScenario scenario, Guid training, object[] days, bool? opensByDay) =>
        scenario.Send(HttpMethod.Put, $"/api/admin/sipats/{training}/plan", new { days, opensByDay });

    private static async Task<JsonElement> SummaryAsync(TrainingAudienceScenario scenario, Guid training) =>
        (await scenario.Get("/api/admin/sipat-plans")).EnumerateArray().Single(item => item.GetProperty("sipatEventId").GetGuid() == training);

    private static async Task<(Guid TrackId, Guid LessonId)> LessonAsync(SipatOnlineApiFactory factory, Guid training, int day)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var track = await db.LearningTracks.AsNoTracking().SingleAsync(item => item.SipatEventId == training && item.DayPosition == day);
        return (track.Id, (await db.LearningLessons.AsNoTracking().SingleAsync(item => item.RevisionId == track.CurrentRevisionId)).Id);
    }

    /// <summary>Whether the file of the video would be served to the person.</summary>
    private static async Task<bool> HasMediaAsync(SipatOnlineApiFactory factory, string name, Guid lessonId)
    {
        var person = await PersonAsync(factory, name);
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ILessonMediaStore>()
            .FindAssignedCatalogMediaAsync(SipatOnlineApiFactory.DefaultTenantId, person, lessonId, SipatOnline.Sipats.Contracts.TrainingFreeze.None, CancellationToken.None) is not null;
    }

    private static async Task<Guid> PersonAsync(SipatOnlineApiFactory factory, string name)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Users.Where(user => user.DisplayName == name).Select(user => user.Id).SingleAsync();
    }

    private static async Task<HttpClient> SignInAsync(SipatOnlineApiFactory factory, string login)
    {
        var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://integration-test.localhost"),
            AllowAutoRedirect = false
        });
        await SendAsync(client, HttpMethod.Post, "/api/identity/login", new LoginRequest(login, "SenhaInicial123"), HttpStatusCode.NoContent);
        return client;
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string path, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await client.GetAsync(path);
        return await ReadAsync(response, expected);
    }

    private static async Task<JsonElement> SendAsync(HttpClient client, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
