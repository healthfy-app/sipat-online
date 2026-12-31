using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Api.Middleware;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Videos;
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

namespace SipatOnline.IntegrationTests.Learning.Observation;

/// <summary>
/// The operation inside a company opens the pages of its participants. It finds the day Ana has, what she can play and what
/// she said, with nothing of hers in it; and when it leaves, every table is as it was.
/// </summary>
public sealed class ObservationApiTests
{
    private const string Observed = "/api/admin/observation";
    private static readonly byte[] File = [0, 0, 0, 24, 102, 116, 121, 112, 105, 115, 111, 109, 0, 0, 0, 0];

    [DockerFact]
    public async Task Looking_at_everything_a_participant_has_changes_nothing()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var (track, lesson, comment) = await AnaInHerDayAsync(scenario);
        // not out yet: hers it is not, and here it does not show
        await scenario.TrainingAsync("Rascunho", days: 1);
        using var operation = await scenario.OperationAsync();
        var (day, video) = ($"{Observed}/tracks/{track}", $"{Observed}/tracks/{track}/lessons/{lesson}");
        // going into the company is written down, once a day, as from any page of its administration: looking around it is not
        await LookAsync(operation, scenario, "/api/admin/registry");
        var before = await EveryTable.HoldsAsync(scenario);

        var home = await LookAsync(operation, scenario, $"{Observed}/home");
        var listed = Assert.Single(home.GetProperty("tracks").EnumerateArray());
        Assert.Equal((track, 0), (Id(listed), listed.GetProperty("progressPercentage").GetInt32()));
        var shown = Assert.Single((await LookAsync(operation, scenario, day)).GetProperty("lessons").EnumerateArray());
        Assert.Equal((lesson, 0), (Id(shown), shown.GetProperty("lastPlaybackPositionMilliseconds").GetInt64()));
        var game = Assert.Single((await LookAsync(operation, scenario, $"{day}/activities")).GetProperty("items").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, game.GetProperty("outcome").ValueKind);

        var like = await LookAsync(operation, scenario, $"{video}/like");
        Assert.Equal((false, 1), (like.GetProperty("liked").GetBoolean(), like.GetProperty("count").GetInt32()));
        var said = Assert.Single((await LookAsync(operation, scenario, $"{video}/comments")).GetProperty("items").EnumerateArray());
        Assert.Equal((comment, "ana", false), (said.GetProperty("id").GetInt64(), said.GetProperty("author").GetString(), said.GetProperty("mine").GetBoolean()));
        Assert.Equal(0, (await LookAsync(operation, scenario, $"{Observed}/comments/{comment}/replies")).GetArrayLength());

        // the addresses it is given are doors it opens: the picture of the training, and the file of the video
        Assert.Equal(HttpStatusCode.OK, await StatusOf(operation, listed.GetProperty("sipatCoverUrl").GetString()!));
        var media = await LookAsync(operation, scenario, $"{video}/playback");
        await using (await KeptFile.OfAsync(scenario, media.GetProperty("videoId").GetGuid()))
            Assert.Equal(File, await operation.GetByteArrayAsync(media.GetProperty("url").GetString()));

        Assert.Equal(before, await EveryTable.HoldsAsync(scenario));
    }

    [DockerFact]
    public async Task Nobody_else_opens_it()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var (track, lesson, comment) = await AnaInHerDayAsync(scenario);
        using var ana = await scenario.SignInAsync("ana");
        string[] doors =
        [
            "home", $"tracks/{track}", $"tracks/{track}/activities", $"tracks/{track}/lessons/{lesson}/playback",
            $"tracks/{track}/lessons/{lesson}/like", $"tracks/{track}/lessons/{lesson}/comments", $"comments/{comment}/replies"
        ];

        foreach (var door in doors)
            Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (await StatusOf(ana, $"{Observed}/{door}"), await StatusOf(scenario.Admin, $"{Observed}/{door}")));
    }

    /// <summary>Ana watched a little of her only day, liked its video, said so and finished its game.</summary>
    private static async Task<(Guid Track, Guid Lesson, long Comment)> AnaInHerDayAsync(TrainingAudienceScenario scenario)
    {
        var plant = await scenario.UnitAsync("Fábrica");
        await scenario.PersonAsync("ana", plant);
        var training = await scenario.TrainingAsync("SIPAT", days: 1, (plant, null));
        var editor = $"/api/admin/training-editor/courses/{await CourseOfAsync(scenario, training)}";
        var quiz = Id(await scenario.Send(HttpMethod.Post, "/api/admin/training-editor/modules", CoordinatorScenario.Quiz("Capacete"), HttpStatusCode.Created));
        await scenario.Send(HttpMethod.Put, $"{editor}/modules", new { items = new[] { new { moduleId = quiz, afterVideoCount = 1 } } });
        await SendFile(scenario.Admin, HttpMethod.Put, $"{editor}/cover", "cover", PngPicture.Noise(20, 20));
        await scenario.LaunchAsync(training);
        var (track, lesson) = await scenario.FirstLessonAsync(training);

        using var ana = await scenario.SignInAsync("ana");
        var (day, video) = ($"/api/learning/tracks/{track}", $"/api/learning/tracks/{track}/lessons/{lesson}");
        await TrainingAudienceScenario.SendAs(ana, HttpMethod.Put, $"{video}/position", new { positionMilliseconds = 1000 });
        await TrainingAudienceScenario.SendAs(ana, HttpMethod.Put, $"{video}/like", new { liked = true });
        var place = (await Get(ana, $"{day}/activities")).GetProperty("items")[0].GetProperty("id").GetString();
        await TrainingAudienceScenario.SendAs(ana, HttpMethod.Put, $"{day}/activities/{place}/outcome", new { outcome = "completed", score = 10, stars = 3, gameId = quiz });
        var said = await TrainingAudienceScenario.SendAs(ana, HttpMethod.Post, $"{video}/comments", new { text = "Muito bom" });
        return (track, lesson, said.GetProperty("id").GetInt64());
    }

    /// <summary>As the page asks: naming the company the operation is in.</summary>
    private static async Task<JsonElement> LookAsync(HttpClient operation, TrainingAudienceScenario company, string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(PlatformCompanyContextMiddleware.HeaderName, company.TenantId.ToString("D"));
        using var response = await operation.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode}: {text}");
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    /// <summary>The file of a video of the scenario, there until the test ends with it.</summary>
    private sealed class KeptFile(IPlatformCourseVideoStorage storage, Guid videoId) : IAsyncDisposable
    {
        public static async Task<KeptFile> OfAsync(TrainingAudienceScenario scenario, Guid videoId)
        {
            var storage = scenario.Factory.Services.GetRequiredService<IPlatformCourseVideoStorage>();
            using var content = new MemoryStream(File);
            Assert.True((await storage.SaveAsync(videoId, content, "video/mp4", File.Length, CancellationToken.None)).IsSuccess);
            return new KeptFile(storage, videoId);
        }

        public async ValueTask DisposeAsync() => await storage.DeleteAsync(videoId, CancellationToken.None);
    }
}
