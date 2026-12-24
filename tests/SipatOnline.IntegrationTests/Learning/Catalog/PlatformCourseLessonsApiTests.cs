using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Endpoints.Catalog;

namespace SipatOnline.IntegrationTests.Learning.Catalog;

/// <summary>
/// The videos of a course grouped in lessons, with titles and copies of its own.
/// </summary>
public sealed class PlatformCourseLessonsApiTests : PlatformCatalogScene
{
    [DockerFact]
    public async Task Course_GroupsVideosInLessons_WithCourseOnlyTitlesAndCopies()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);
        }

        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://integration-test.localhost"),
            AllowAutoRedirect = false
        });
        using var login = await SendAsync(client, HttpMethod.Post, "/api/platform/identity/login",
            new LoginRequest("platform-operator", "PlatformPassword123"));
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        var a = await SeedVideoAsync(factory, "Abertura");
        var b = await SeedVideoAsync(factory, "Postura");
        var c = await SeedVideoAsync(factory, "Encerramento");

        using var created = await SendAsync(client, HttpMethod.Post, "/api/platform/catalog/courses",
            new CreatePlatformCourseRequest("Ergonomia", "Postura", false));
        var courseId = (await ReadAsync(created)).GetProperty("id").GetGuid();

        using var linked = await SendAsync(client, HttpMethod.Put, $"/api/platform/catalog/courses/{courseId}/structure", OneLesson(a, b));
        var only = Assert.Single((await ReadAsync(linked)).GetProperty("lessons").EnumerateArray());
        Assert.Equal(2, only.GetProperty("videoIds").GetArrayLength());

        // estrutura: duas aulas, um vídeo movido, título só neste curso
        var lessonId = only.GetProperty("id").GetGuid();
        using var structure = await SendAsync(client, HttpMethod.Put, $"/api/platform/catalog/courses/{courseId}/structure",
            new SetPlatformCourseStructureRequest(
            [
                new CourseLessonRequest(lessonId, "Introdução", "Boas-vindas", [new CourseLessonVideoRequest(a, "Boas-vindas à ergonomia")]),
                new CourseLessonRequest(null, "Prática", null, [new CourseLessonVideoRequest(b, null), new CourseLessonVideoRequest(c, null)])
            ]));
        Assert.Equal(HttpStatusCode.OK, structure.StatusCode);
        var saved = await ReadAsync(structure);
        var savedLessons = saved.GetProperty("lessons").EnumerateArray().ToArray();
        Assert.Equal(["Introdução", "Prática"], savedLessons.Select(item => item.GetProperty("title").GetString()));
        Assert.Equal(lessonId, savedLessons[0].GetProperty("id").GetGuid());
        var videos = saved.GetProperty("videos").EnumerateArray().ToArray();
        Assert.Equal(["Boas-vindas à ergonomia", "Postura", "Encerramento"], videos.Select(item => item.GetProperty("title").GetString()));
        Assert.Equal("Abertura", videos[0].GetProperty("libraryTitle").GetString());
        Assert.Equal(savedLessons[1].GetProperty("id").GetGuid(), videos[1].GetProperty("lessonId").GetGuid());

        // o título da biblioteca continua o original
        using (var library = await client.GetAsync($"https://{Host}/api/platform/catalog/videos"))
        {
            var titles = (await ReadAsync(library)).EnumerateArray().Select(item => item.GetProperty("video").GetProperty("title").GetString()).ToArray();
            Assert.Contains("Abertura", titles);
            Assert.DoesNotContain("Boas-vindas à ergonomia", titles);
        }

        // validações
        foreach (var invalid in new SetPlatformCourseStructureRequest[]
        {
            new([new CourseLessonRequest(null, "  ", null, [])]),
            new([new CourseLessonRequest(null, "A", null, [new CourseLessonVideoRequest(a, null)]), new CourseLessonRequest(null, "B", null, [new CourseLessonVideoRequest(a, null)])]),
        })
        {
            using var rejected = await SendAsync(client, HttpMethod.Put, $"/api/platform/catalog/courses/{courseId}/structure", invalid);
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        }
        using (var unknownVideo = await SendAsync(client, HttpMethod.Put, $"/api/platform/catalog/courses/{courseId}/structure",
            new SetPlatformCourseStructureRequest([new CourseLessonRequest(null, "A", null, [new CourseLessonVideoRequest(Guid.NewGuid(), null)])])))
            Assert.Equal(HttpStatusCode.NotFound, unknownVideo.StatusCode);

        // a cópia leva aulas e títulos
        using var copy = await SendAsync<object>(client, HttpMethod.Post, $"/api/platform/catalog/courses/{courseId}/duplicate", null);
        var copied = await ReadAsync(copy);
        Assert.Equal(["Introdução", "Prática"], copied.GetProperty("lessons").EnumerateArray().Select(item => item.GetProperty("title").GetString()));
        Assert.Equal("Boas-vindas à ergonomia", copied.GetProperty("videos")[0].GetProperty("title").GetString());
        Assert.NotEqual(lessonId, copied.GetProperty("lessons")[0].GetProperty("id").GetGuid());
    }
}
