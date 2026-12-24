using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Conversion;

/// <summary>
/// What may be done with a video that is still being converted, and uploading with conversion turned off.
/// </summary>
public sealed class ProcessingVideoApiTests : VideoConversionScene
{
    [DockerFfmpegFact]
    public async Task Refuses_a_processing_video_in_a_day()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        using var client = await OperatorClient(factory);
        var uploaded = await Upload(client, await File.ReadAllBytesAsync(await GenerateVideo("day.mp4", seconds: 2)), "Abertura");
        var videoId = uploaded.GetProperty("id").GetGuid();
        using var created = await Send(client, HttpMethod.Post, "/api/platform/catalog/courses", new { title = "SIPAT 2026", description = (string?)null });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var daysPath = $"/api/platform/catalog/courses/{(await Read(created)).GetProperty("id").GetGuid()}/days";
        var program = new { days = new[] { LaunchedTraining.Day("Dia 1", [videoId]) } };

        using (var refused = await Send(client, HttpMethod.Put, daysPath, program))
        {
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            var problem = await Read(refused);
            Assert.Equal("learning.program.video_processing", problem.GetProperty("code").GetString());
            Assert.Contains("\"Abertura\" ainda está sendo preparado", problem.GetProperty("detail").GetString());
        }

        Assert.True(await ConvertNext(factory));

        using var accepted = await Send(client, HttpMethod.Put, daysPath, program);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
    }

    [DockerFact]
    public async Task Keeps_uploading_as_before_when_conversion_is_off()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString, enabled: false);
        using var client = await OperatorClient(factory);

        var uploaded = await Upload(client, TinyMp4, "Sem conversão");

        Assert.Equal("Ready", uploaded.GetProperty("status").GetString());
        Assert.False(uploaded.GetProperty("hasSd480").GetBoolean());
        Assert.False(Directory.Exists(WorkPath));
        await using var scope = factory.Services.CreateAsyncScope();
        Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().VideoConversionJobs.CountAsync());
    }

    [DockerFact]
    public async Task Previews_a_processing_video_as_conflict()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        using var client = await OperatorClient(factory);
        var videoId = (await Upload(client, TinyMp4, "Processando")).GetProperty("id").GetGuid();

        using var file = await client.GetAsync($"https://{Host}/api/platform/catalog/videos/{videoId}/file");

        Assert.Equal(HttpStatusCode.Conflict, file.StatusCode);
        Assert.Equal("learning.platform_course.video_processing", (await Read(file)).GetProperty("code").GetString());
    }

    [DockerFact]
    public async Task Refuses_adding_a_processing_video_to_a_course_but_keeps_one_uploaded_into_it()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString);
        using var client = await OperatorClient(factory);
        var other = (await Upload(client, TinyMp4, "Convertendo")).GetProperty("id").GetGuid();
        using var created = await Send(client, HttpMethod.Post, "/api/platform/catalog/courses", new { title = "Curso", description = (string?)null });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var courseId = (await Read(created)).GetProperty("id").GetGuid();

        using (var refused = await PlaceAsync(other))
        {
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            var problem = await Read(refused);
            Assert.Equal("learning.platform_course.video_not_ready", problem.GetProperty("code").GetString());
            Assert.Contains("\"Convertendo\" ainda não está pronto", problem.GetProperty("detail").GetString());
        }

        var inside = (await UploadInto(client, courseId, TinyMp4, "Dentro do curso")).GetProperty("id").GetGuid();
        using var kept = await PlaceAsync(inside);
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);

        Task<HttpResponseMessage> PlaceAsync(Guid videoId) => Send(client, HttpMethod.Put, $"/api/platform/catalog/courses/{courseId}/structure", new
        {
            lessons = new[] { new { id = (Guid?)null, title = "Aula 1", description = (string?)null, videos = new[] { new { videoId, title = (string?)null } } } }
        });
    }

    private static async Task<JsonElement> UploadInto(HttpClient client, Guid courseId, byte[] bytes, string title)
    {
        var token = await client.GetFromJsonAsync<AntiforgeryTokenResponse>($"https://{Host}/api/identity/antiforgery");
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        content.Add(file, "video", "video.mp4");
        content.Add(new StringContent(title), "title");
        content.Add(new StringContent("1234"), "durationMilliseconds");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://{Host}/api/platform/catalog/courses/{courseId}/videos") { Content = content };
        request.Headers.Add("X-CSRF-TOKEN", token!.RequestToken);
        using var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await Read(response);
    }
}
