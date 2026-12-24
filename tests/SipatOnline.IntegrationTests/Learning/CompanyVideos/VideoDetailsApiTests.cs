using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.IntegrationTests.Learning.CompanyVideos;

/// <summary>
/// What hangs on a video of the library, from its card: its name, its picture, its subtitles, the translations and the dub.
/// The operation changes any video; a company, its own only.
/// </summary>
public sealed class VideoDetailsApiTests
{
    private const string Library = "/api/platform/catalog/videos";
    private const string Vtt = "WEBVTT\n\n00:00:01.000 --> 00:00:03.000\nBom dia, equipe.\n";

    [DockerFact]
    public async Task A_video_is_renamed_and_pictured_by_the_operation_and_by_the_company_it_is_of()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await using var other = await scenario.OtherCompanyAsync("outra", "Outra");
        using var operation = await scenario.OperationAsync();
        var (operations, own) = (await AddVideoAsync(scenario, null), await AddVideoAsync(scenario, scenario.TenantId));

        // the name
        await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"{Library}/{operations}/title", new { title = "  Altura " }, HttpStatusCode.NoContent);
        var invalid = await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"{Library}/{operations}/title", new { title = " " }, HttpStatusCode.BadRequest);
        Assert.Equal("company_videos.title_invalid", invalid.GetProperty("code").GetString());
        await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"{Library}/{Guid.NewGuid()}/title", new { title = "Altura" }, HttpStatusCode.NotFound);
        await scenario.Send(HttpMethod.Put, $"/api/admin/company-videos/{own}", new { title = "Nosso vídeo" }, HttpStatusCode.NoContent);
        await scenario.Send(HttpMethod.Put, $"/api/admin/company-videos/{operations}", new { title = "Tomado" }, HttpStatusCode.NotFound);
        await other.Send(HttpMethod.Put, $"/api/admin/company-videos/{own}", new { title = "Tomado" }, HttpStatusCode.NotFound);
        var titles = (await GetAsync(operation, Library)).EnumerateArray()
            .ToDictionary(item => item.GetProperty("video").GetProperty("id").GetGuid(), item => item.GetProperty("video").GetProperty("title").GetString());
        Assert.Equal(("Altura", "Nosso vídeo"), (titles[operations], titles[own]));

        // the picture
        var picture = PngPicture.Noise(20, 20);
        using (var set = await SendAsync(operation, HttpMethod.Put, $"{Library}/{operations}/thumbnail", Form(picture)))
        {
            Assert.Equal(HttpStatusCode.OK, set.StatusCode);
            var address = (await JsonOf(set)).GetProperty("thumbnailUrl").GetString()!;
            Assert.StartsWith($"{Library}/{operations:D}/thumbnail?v=", address, StringComparison.Ordinal);
            using var shown = await operation.GetAsync(address);
            Assert.Equal((HttpStatusCode.OK, "nosniff"), (shown.StatusCode, Assert.Single(shown.Headers.GetValues("X-Content-Type-Options"))));
            Assert.True(shown.Headers.CacheControl is { Private: true, MaxAge.TotalDays: 365 });
        }

        using (var fake = await SendAsync(operation, HttpMethod.Put, $"{Library}/{operations}/thumbnail", Form("isto não é uma imagem"u8.ToArray())))
            await AssertRefused(fake, HttpStatusCode.BadRequest, "video.thumbnail_content_invalid");
        using (var none = await SendAsync(operation, HttpMethod.Put, $"{Library}/{operations}/thumbnail", Form(picture, "foto")))
            await AssertRefused(none, HttpStatusCode.BadRequest, "video.thumbnail_size_invalid");
        using (var set = await SendAsync(scenario.Admin, HttpMethod.Put, $"/api/admin/company-videos/{own}/thumbnail", Form(picture)))
            Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        using (var taken = await SendAsync(other.Admin, HttpMethod.Put, $"/api/admin/company-videos/{own}/thumbnail", Form(picture)))
            Assert.Equal(HttpStatusCode.NotFound, taken.StatusCode);

        // the card of a company asks for the picture of any video it can use, and never sees another company's
        Assert.Equal(HttpStatusCode.OK, await StatusOf(scenario.Admin, $"/api/admin/training-editor/videos/{own}/thumbnail"));
        Assert.Equal(HttpStatusCode.OK, await StatusOf(scenario.Admin, $"/api/admin/training-editor/videos/{operations}/thumbnail"));
        Assert.Equal(HttpStatusCode.NotFound, await StatusOf(other.Admin, $"/api/admin/training-editor/videos/{own}/thumbnail"));

        using (var removed = await SendAsync(operation, HttpMethod.Delete, $"{Library}/{operations}/thumbnail"))
            Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, await StatusOf(operation, $"{Library}/{operations}/thumbnail"));
    }

    [DockerFact]
    public async Task Subtitles_are_asked_for_sent_translated_dubbed_and_turned_off()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        using var operation = await scenario.OperationAsync();
        var (video, silent) = (await AddVideoAsync(scenario, null), await AddVideoAsync(scenario, null));
        Task<JsonElement> Post(string path, object body, HttpStatusCode expected = HttpStatusCode.OK) =>
            TrainingAudienceScenario.SendAs(operation, HttpMethod.Post, $"{Library}/{path}", body, expected);

        // asked for, it waits; there is nothing to translate or to speak yet
        Assert.Equal("None", StatusOf(await GetAsync(operation, $"{Library}/{video}/captions")));
        Assert.Equal("Queued", StatusOf(await Post($"{silent}/captions", new { })));
        await Post($"{Guid.NewGuid()}/captions", new { }, HttpStatusCode.NotFound);
        Assert.Equal("captions.nothing_to_translate", CodeOf(await Post($"{video}/captions/es/translate", new { }, HttpStatusCode.BadRequest)));
        Assert.Equal("dubs.nothing_to_speak", CodeOf(await Post($"{video}/dubs/es", new { voice = "male" }, HttpStatusCode.BadRequest)));

        // the corrected file of the operation: the translations are made again from it
        var sent = await UploadAsync(operation, video, "pt-BR", Vtt);
        Assert.Equal("Ready", StatusOf(sent));
        Assert.Equal(["es", "libras"], sent.GetProperty("translations").EnumerateArray().Select(item => item.GetProperty("language").GetString()));
        using (var refused = await SendAsync(operation, HttpMethod.Put, $"{Library}/{video}/captions/pt-BR", Text("sem fala")))
            await AssertRefused(refused, HttpStatusCode.BadRequest, "captions.file_invalid");
        using (var unknown = await SendAsync(operation, HttpMethod.Put, $"{Library}/{video}/captions/fr", Text(Vtt)))
            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);

        using (var file = await operation.GetAsync($"{Library}/{video}/captions/pt-BR"))
        {
            Assert.Equal((HttpStatusCode.OK, "text/vtt"), (file.StatusCode, file.Content.Headers.ContentType?.MediaType));
            Assert.Contains("Bom dia, equipe.", await file.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }

        // not made yet
        using (var file = await operation.GetAsync($"{Library}/{video}/captions/es"))
            await AssertRefused(file, HttpStatusCode.NotFound, "learning.platform_course.video_file_not_made");

        // "passar na frente": only what waits
        await Post($"{video}/queue/front", new { language = "es", dub = false });
        Assert.Equal("queue.not_waiting", CodeOf(await Post($"{video}/queue/front", new { language = (string?)null, dub = false }, HttpStatusCode.BadRequest)));

        // a translation corrected by hand, asked for again, and the dub spoken from it
        Assert.True(Translation(await UploadAsync(operation, video, "es", Vtt), "es").GetProperty("revised").GetBoolean());
        Assert.Equal("Queued", StatusOf(Translation(await Post($"{video}/captions/es/translate", new { }), "es")));
        var dubbed = Assert.Single((await Post($"{video}/dubs/es", new { voice = "male" })).GetProperty("dubs").EnumerateArray());
        Assert.Equal(("Queued", "male", 0), (StatusOf(dubbed), dubbed.GetProperty("voice").GetString(), dubbed.GetProperty("people").GetArrayLength()));
        await Post($"{video}/queue/front", new { language = "es", dub = true });
        Assert.Equal(HttpStatusCode.NotFound, await StatusOf(operation, $"{Library}/{video}/dubs/es"));

        // a voice for each person: the cast is of the video, and one voice is changed without touching the other
        dubbed = Assert.Single((await Post($"{video}/dubs/es", new { voice = "each" })).GetProperty("dubs").EnumerateArray());
        Assert.Equal(("each", 0), (dubbed.GetProperty("voice").GetString(), dubbed.GetProperty("people").GetArrayLength()));
        Task<JsonElement> Recast(int person, string voice, HttpStatusCode expected = HttpStatusCode.OK) =>
            TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"{Library}/{video}/dubs/es/people/{person}", new { voice }, expected);
        Assert.Equal("dubs.person_not_found", CodeOf(await Recast(2, "male", HttpStatusCode.NotFound)));
        await KeepTwoWomenAsync(scenario, video);
        dubbed = Assert.Single((await Recast(2, "male")).GetProperty("dubs").EnumerateArray());
        Assert.Equal(("Queued", "each"), (StatusOf(dubbed), dubbed.GetProperty("voice").GetString()));
        Assert.Equal(
            [(1, "female", 1.0), (2, "male", 12.0)],
            dubbed.GetProperty("people").EnumerateArray()
                .Select(person => (person.GetProperty("number").GetInt32(), person.GetProperty("voice").GetString()!, person.GetProperty("speaksAt").GetDouble())));

        // off, the file stays; what was never made cannot be turned off
        Assert.Equal("Disabled", StatusOf(await DisableAsync(operation, video, true)));
        Assert.Equal(HttpStatusCode.OK, await StatusOf(operation, $"{Library}/{video}/captions/pt-BR"));
        Assert.Equal("Ready", StatusOf(await DisableAsync(operation, video, false)));
        await DisableAsync(operation, await AddVideoAsync(scenario, null), true, HttpStatusCode.NotFound);
    }

    [DockerFact]
    public async Task The_queue_of_the_library_is_followed_paused_and_sent_to_another_language()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        using var operation = await scenario.OperationAsync();
        var (captioned, silent) = (await AddVideoAsync(scenario, null), await AddVideoAsync(scenario, null));
        await UploadAsync(operation, captioned, "pt-BR", Vtt);
        const string Queue = "/api/platform/catalog/captions";

        var listed = (await GetAsync(operation, $"{Queue}/videos")).EnumerateArray().Select(item => item.GetProperty("videoId").GetGuid()).ToHashSet();
        Assert.Superset(new HashSet<Guid> { captioned, silent }, listed);

        var asked = await TrainingAudienceScenario.SendAs(operation, HttpMethod.Post, $"{Queue}/translate", new { language = "en" });
        Assert.Equal(1, asked.GetProperty("asked").GetInt32());
        Assert.False(asked.GetProperty("progress").GetProperty("paused").GetBoolean());
        Assert.Equal(0, (await TrainingAudienceScenario.SendAs(operation, HttpMethod.Post, $"{Queue}/translate", new { language = "en" })).GetProperty("asked").GetInt32());

        var paused = await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"{Queue}/paused", new { paused = true });
        Assert.True(paused.GetProperty("paused").GetBoolean());
        var progress = await GetAsync(operation, $"{Queue}/progress");
        Assert.True(progress.GetProperty("paused").GetBoolean());
        Assert.True(progress.GetProperty("captioned").GetInt32() >= 1);
        // the queue is the operation's
        Assert.NotEqual(HttpStatusCode.OK, await StatusOf(scenario.Admin, $"{Queue}/progress"));
    }

    private static async Task<Guid> AddVideoAsync(TrainingAudienceScenario scenario, Guid? owner)
    {
        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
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
        if (owner is { } company) db.CompanyVideos.Add(new CompanyVideoEntity { VideoId = video.Id, TenantId = company });
        await db.SaveChangesAsync();
        return video.Id;
    }

    /// <summary>What hearing the video would give: two women, one after the other.</summary>
    private static async Task KeepTwoWomenAsync(TrainingAudienceScenario scenario, Guid videoId)
    {
        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        var heard = new HeardPeople(
            [new SpeakingTurn(1, 9, 0), new SpeakingTurn(12, 20, 1)], new Dictionary<int, double> { [0] = 210, [1] = 225 });
        await scope.ServiceProvider.GetRequiredService<IVideoCasts>().KeepAsync(VideoCast.Of(videoId, heard), default);
    }

    private static async Task<JsonElement> UploadAsync(HttpClient client, Guid videoId, string language, string vtt)
    {
        using var response = await SendAsync(client, HttpMethod.Put, $"{Library}/{videoId}/captions/{language}", Text(vtt));
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await JsonOf(response);
    }

    private static Task<JsonElement> DisableAsync(
        HttpClient client, Guid videoId, bool disabled, HttpStatusCode expected = HttpStatusCode.OK) =>
        TrainingAudienceScenario.SendAs(client, HttpMethod.Put, $"{Library}/{videoId}/captions/disabled", new { disabled }, expected);

    private static JsonElement Translation(JsonElement state, string language) =>
        state.GetProperty("translations").EnumerateArray().Single(item => item.GetProperty("language").GetString() == language);

    private static string? StatusOf(JsonElement state) => state.GetProperty("status").GetString();

    private static string? CodeOf(JsonElement problem) => problem.GetProperty("code").GetString();

    private static StringContent Text(string vtt) => new(vtt, Encoding.UTF8, "text/vtt");

    private static MultipartFormDataContent Form(byte[] picture, string field = "image")
    {
        var file = new ByteArrayContent(picture);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        return new MultipartFormDataContent { { file, field, "foto.png" } };
    }

    /// <summary>A write with the antiforgery token and a body that is not JSON.</summary>
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, HttpContent? content = null)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }

    private static async Task<HttpStatusCode> StatusOf(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        return response.StatusCode;
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return await JsonOf(response);
    }

    private static async Task AssertRefused(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, CodeOf(await JsonOf(response)));
    }

    private static async Task<JsonElement> JsonOf(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.Clone();
    }
}
