using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// The likes of the videos, the feedback of a like, the likes of the comments and what the operation sees of them,
/// pushed to their edges: taps at the same moment, words that are refused, people who do not have the training,
/// another company, a day published again, comments turned off, comments taken back and the time that erases them.
/// </summary>
public sealed class VideoLikeApiTests
{
    [DockerFact]
    public async Task VideoLikes_AndTheirFeedback_HoldAtTheEdges()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        var plant = await scenario.UnitAsync("Fábrica");
        var office = await scenario.UnitAsync("Escritório");
        await scenario.PersonAsync("ana", plant);
        await scenario.PersonAsync("beto", plant);
        await scenario.PersonAsync("carla", office);
        var training = await scenario.TrainingAsync("SIPAT", days: 1);
        await scenario.AudienceAsync(training, [(plant, null)]);
        await scenario.LaunchAsync(training);
        var (trackId, lessonId) = await FirstLessonAsync(factory, training);
        var like = $"/api/learning/tracks/{trackId}/lessons/{lessonId}/like";
        var comments = $"/api/learning/tracks/{trackId}/lessons/{lessonId}/comments";
        using var ana = await SignInAsync(factory, "ana");
        using var beto = await SignInAsync(factory, "beto");
        using var carla = await SignInAsync(factory, "carla");
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");

        var nothing = await GetAsync(ana, like);
        Assert.False(nothing.GetProperty("liked").GetBoolean());
        Assert.Equal(0, nothing.GetProperty("count").GetInt32());

        // eight taps at the same moment (a nervous thumb on a bad connection) are one like
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => SendAsync(ana, like, new { liked = true }, HttpMethod.Put)));
        var liked = await GetAsync(ana, like);
        Assert.True(liked.GetProperty("liked").GetBoolean());
        Assert.Equal(1, liked.GetProperty("count").GetInt32());
        Assert.Equal(JsonValueKind.Null, liked.GetProperty("comment").ValueKind);
        Assert.Equal(2, (await SendAsync(beto, like, new { liked = true }, HttpMethod.Put)).GetProperty("count").GetInt32());
        // taking back what was never given changes nothing
        await SendAsync(carla, like, new { liked = false }, HttpMethod.Put, HttpStatusCode.NotFound);

        // the feedback of the like: what is refused, and why
        var feedback = $"{like}/comment";
        Assert.Equal("comments.empty", await CodeAsync(ana, feedback, new { text = " ​​ " }, HttpMethod.Put, HttpStatusCode.BadRequest));
        Assert.Equal("comments.too_long", await CodeAsync(ana, feedback, new { text = string.Concat(Enumerable.Repeat("ab", 501)) }, HttpMethod.Put, HttpStatusCode.BadRequest));
        Assert.Equal("comments.too_long", await CodeAsync(ana, feedback, new { text = string.Concat(Enumerable.Repeat("ab", 2500)) }, HttpMethod.Put, HttpStatusCode.BadRequest));
        Assert.Equal("comments.unsafe", await CodeAsync(ana, feedback, new { text = "baixe em www.golpe.com" }, HttpMethod.Put, HttpStatusCode.UnprocessableEntity));
        Assert.Equal("comments.unsafe", await CodeAsync(ana, feedback, new { text = "me chama em ana@empresa.com" }, HttpMethod.Put, HttpStatusCode.UnprocessableEntity));
        // exactly the most it takes, then accents, emoji and words in other scripts, all kept as written
        Assert.Equal(1000, (await SendAsync(ana, feedback, new { text = string.Concat(Enumerable.Repeat("ab", 500)) }, HttpMethod.Put)).GetProperty("comment").GetString()!.Length);
        // a key held down is shortened, as in the chat
        Assert.True((await SendAsync(ana, feedback, new { text = new string('a', 1001) }, HttpMethod.Put)).GetProperty("comment").GetString()!.Length < 100);
        const string words = "  Ótimo vídeo 👷‍♀️🦺 — ação, atenção e segurança 安全 أمان  ";
        Assert.Equal(words.Trim(), (await SendAsync(ana, feedback, new { text = words }, HttpMethod.Put)).GetProperty("comment").GetString());
        // the feedback is not one of the comments under the video
        Assert.Equal(0, (await GetAsync(beto, comments)).GetProperty("total").GetInt32());

        // the list of videos marks what the person liked, with their feedback; nobody else's
        var mine = Assert.Single((await GetAsync(ana, "/api/learning/video-reactions")).EnumerateArray());
        Assert.Equal(lessonId, mine.GetProperty("lessonId").GetGuid());
        Assert.Equal(words.Trim(), mine.GetProperty("comment").GetString());
        Assert.Equal(JsonValueKind.Null, Assert.Single((await GetAsync(beto, "/api/learning/video-reactions")).EnumerateArray()).GetProperty("comment").ValueKind);
        Assert.Empty((await GetAsync(carla, "/api/learning/video-reactions")).EnumerateArray());

        // who does not have the training, or is of another company, reaches none of it
        await SendAsync(operation, "/api/platform/companies",
            new CreateTenantRequest("outra-empresa", "Outra Empresa", "outra-admin", "Admin Outra", "AdminPassword123", "Diamante"), expected: HttpStatusCode.Created);
        using var other = await SignInAsync(factory, "outra-admin", "AdminPassword123", "outra-empresa.localhost");
        foreach (var outsider in new[] { carla, other })
        {
            await GetAsync(outsider, like, HttpStatusCode.NotFound);
            await SendAsync(outsider, like, new { liked = true }, HttpMethod.Put, HttpStatusCode.NotFound);
            await SendAsync(outsider, feedback, new { text = "Oi" }, HttpMethod.Put, HttpStatusCode.NotFound);
        }
        // a lesson that does not exist, in a track that exists
        await GetAsync(ana, $"/api/learning/tracks/{trackId}/lessons/{Guid.NewGuid()}/like", HttpStatusCode.NotFound);

        // the day published again gives the lesson another id: the likes and the feedback are still on the video
        var renewed = await RenewLessonAsync(factory, lessonId);
        like = $"/api/learning/tracks/{trackId}/lessons/{renewed}/like";
        var again = await GetAsync(ana, like);
        Assert.Equal(2, again.GetProperty("count").GetInt32());
        Assert.Equal(words.Trim(), again.GetProperty("comment").GetString());

        // the company turns its comments off: the like and its feedback are not comments, they still work
        await scenario.Send(HttpMethod.Put, "/api/admin/comments/settings", new { enabled = false });
        Assert.Equal("Ainda gostei", (await SendAsync(beto, $"{like}/comment", new { text = "Ainda gostei" }, HttpMethod.Put)).GetProperty("comment").GetString());
        await scenario.Send(HttpMethod.Put, "/api/admin/comments/settings", new { enabled = true });

        // a like taken back takes its feedback with it; the next like starts empty, and the box asks again
        await SendAsync(ana, like, new { liked = false }, HttpMethod.Put);
        Assert.Equal("comments.not_found", await CodeAsync(ana, $"{like}/comment", new { text = "Oi" }, HttpMethod.Put, HttpStatusCode.NotFound));
        var relike = await SendAsync(ana, like, new { liked = true }, HttpMethod.Put);
        Assert.Equal(JsonValueKind.Null, relike.GetProperty("comment").ValueKind);
        Assert.Equal(2, relike.GetProperty("count").GetInt32());

        // the copy of one's own data says what they liked and wrote on it
        var data = await GetAsync(beto, "/api/privacy/my-data");
        Assert.Equal(1, data.GetProperty("curtidasNosVideos").GetProperty("quantidade").GetInt32());
        Assert.Equal("Ainda gostei", Assert.Single(data.GetProperty("curtidasNosVideos").GetProperty("comentarios").EnumerateArray()).GetProperty("texto").GetString());

        // the operation sees it; a participant and a company do not
        var report = await GetAsync(operation, "/api/platform/video-likes");
        Assert.Equal(2, report.GetProperty("likes").GetInt32());
        Assert.Equal(1, report.GetProperty("feedbacks").GetInt32());
        Assert.Equal("Ainda gostei", Assert.Single(report.GetProperty("latestFeedback").EnumerateArray()).GetProperty("body").GetString());
        var row = Assert.Single(report.GetProperty("rows").EnumerateArray());
        Assert.Equal(2, row.GetProperty("likes").GetInt32());
        Assert.Equal("Ainda gostei", Assert.Single((await GetAsync(operation,
            $"/api/platform/video-likes/conversation?reference={Uri.EscapeDataString(row.GetProperty("reference").GetString()!)}")).GetProperty("feedback").EnumerateArray()).GetProperty("body").GetString());
        // any period, even one that makes no sense, answers
        foreach (var days in new[] { "7", "30", "90", "0", "-5", "100000" })
            Assert.True((await GetAsync(operation, $"/api/platform/video-likes?days={days}")).GetProperty("likes").GetInt32() >= 0);
        Assert.Equal(0, (await GetAsync(operation, $"/api/platform/video-likes?companyId={Guid.NewGuid()}")).GetProperty("likes").GetInt32());
        Assert.Empty((await GetAsync(operation, "/api/platform/video-likes/conversation?reference=nada")).GetProperty("feedback").EnumerateArray());
        // a period or a company that does not read as one is no filter, never an error
        Assert.Equal(2, (await GetAsync(operation, "/api/platform/video-likes?days=abc&companyId=xyz")).GetProperty("likes").GetInt32());
        await GetAsync(operation, "/api/platform/video-likes/conversation?companyId=nada");
        // the routes of the operation do not even exist on a company's address
        await GetAsync(ana, "/api/platform/video-likes", HttpStatusCode.NotFound);
        await GetAsync(other, "/api/platform/video-likes", HttpStatusCode.NotFound);

        // the company's administrator reads their own company: what was said and who said it, and nothing of the operation's addresses
        var own = await scenario.Get("/api/admin/video-likes");
        Assert.Equal(2, own.GetProperty("likes").GetInt32());
        Assert.Empty(own.GetProperty("companies").EnumerateArray());
        var signed = Assert.Single(own.GetProperty("latestFeedback").EnumerateArray());
        Assert.Equal("Ainda gostei", signed.GetProperty("body").GetString());
        var author = Assert.Single(report.GetProperty("latestFeedback").EnumerateArray()).GetProperty("author").GetString();
        Assert.Equal(author, signed.GetProperty("author").GetString());
        Assert.DoesNotContain("/api/platform/", own.GetRawText(), StringComparison.Ordinal);
        var asked = $"/api/admin/video-likes/conversation?reference={Uri.EscapeDataString(row.GetProperty("reference").GetString()!)}";
        Assert.Equal(author, Assert.Single((await scenario.Get(asked)).GetProperty("feedback").EnumerateArray()).GetProperty("author").GetString());
        // another company reads nothing of it, not even by naming it; a participant has no such page
        var theirs = await GetAsync(other, $"/api/admin/video-likes?companyId={SipatOnlineApiFactory.DefaultTenantId}");
        Assert.Equal(0, theirs.GetProperty("likes").GetInt32());
        Assert.Empty(theirs.GetProperty("latestFeedback").EnumerateArray());
        Assert.Empty((await GetAsync(other, $"{asked}&companyId={SipatOnlineApiFactory.DefaultTenantId}")).GetProperty("feedback").EnumerateArray());
        await GetAsync(ana, "/api/admin/video-likes", HttpStatusCode.Forbidden);
        await GetAsync(ana, asked, HttpStatusCode.Forbidden);

        // a training that is deleted takes its likes
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            await new TrainingTraces(db).EraseAsync(SipatOnlineApiFactory.DefaultTenantId, training, CancellationToken.None);
            Assert.Empty(await db.VideoLikes.AsNoTracking().ToListAsync());
        }
    }

    [DockerFact]
    public async Task CommentLikes_CountOnce_FollowTheComment_AndReachTheOperation()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        var plant = await scenario.UnitAsync("Fábrica");
        var office = await scenario.UnitAsync("Escritório");
        await scenario.PersonAsync("ana", plant);
        await scenario.PersonAsync("beto", plant);
        await scenario.PersonAsync("davi", plant);
        await scenario.PersonAsync("carla", office);
        var training = await scenario.TrainingAsync("SIPAT", days: 1);
        await scenario.AudienceAsync(training, [(plant, null)]);
        await scenario.LaunchAsync(training);
        var (trackId, lessonId) = await FirstLessonAsync(factory, training);
        var comments = $"/api/learning/tracks/{trackId}/lessons/{lessonId}/comments";
        using var ana = await SignInAsync(factory, "ana");
        using var beto = await SignInAsync(factory, "beto");
        using var davi = await SignInAsync(factory, "davi");
        using var carla = await SignInAsync(factory, "carla");
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");

        var first = (await SendAsync(ana, comments, new { text = "Usem o protetor auricular" })).GetProperty("id").GetInt64();
        var second = (await SendAsync(davi, comments, new { text = "Bom lembrete" })).GetProperty("id").GetInt64();
        var reply = (await SendAsync(beto, comments, new { text = "Sempre!", parentId = first })).GetProperty("id").GetInt64();
        var fresh = Assert.Single((await GetAsync(beto, comments)).GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetInt64() == first);
        Assert.Equal(0, fresh.GetProperty("likes").GetInt32());
        Assert.False(fresh.GetProperty("liked").GetBoolean());

        // many taps at once are one like; one's own comment can be liked too; an answer is liked like a comment
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => SendAsync(beto, $"/api/learning/comments/{first}/like", new { liked = true }, HttpMethod.Put)));
        Assert.Equal(2, (await SendAsync(ana, $"/api/learning/comments/{first}/like", new { liked = true }, HttpMethod.Put)).GetProperty("likes").GetInt32());
        Assert.Equal(1, (await SendAsync(ana, $"/api/learning/comments/{reply}/like", new { liked = true }, HttpMethod.Put)).GetProperty("likes").GetInt32());
        await SendAsync(davi, $"/api/learning/comments/{second}/like", new { liked = true }, HttpMethod.Put);
        // taking back a like that was never given, twice, changes nothing
        Assert.Equal(1, (await SendAsync(davi, $"/api/learning/comments/{reply}/like", new { liked = false }, HttpMethod.Put)).GetProperty("likes").GetInt32());
        Assert.Equal(1, (await SendAsync(davi, $"/api/learning/comments/{reply}/like", new { liked = false }, HttpMethod.Put)).GetProperty("likes").GetInt32());

        var page = await GetAsync(beto, comments);
        var top = Assert.Single(page.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetInt64() == first);
        Assert.Equal(2, top.GetProperty("likes").GetInt32());
        Assert.True(top.GetProperty("liked").GetBoolean());
        Assert.Equal(1, Assert.Single(top.GetProperty("replies").EnumerateArray()).GetProperty("likes").GetInt32());
        Assert.False(Assert.Single(top.GetProperty("replies").EnumerateArray()).GetProperty("liked").GetBoolean());
        Assert.True(Assert.Single((await GetAsync(ana, $"/api/learning/comments/{first}/replies")).EnumerateArray()).GetProperty("liked").GetBoolean());

        // who does not have the training, another company, or a comment that does not exist
        await SendAsync(operation, "/api/platform/companies",
            new CreateTenantRequest("outra-empresa", "Outra Empresa", "outra-admin", "Admin Outra", "AdminPassword123", "Diamante"), expected: HttpStatusCode.Created);
        using var other = await SignInAsync(factory, "outra-admin", "AdminPassword123", "outra-empresa.localhost");
        foreach (var outsider in new[] { carla, other })
            await SendAsync(outsider, $"/api/learning/comments/{first}/like", new { liked = true }, HttpMethod.Put, HttpStatusCode.NotFound);
        await SendAsync(ana, "/api/learning/comments/999999/like", new { liked = true }, HttpMethod.Put, HttpStatusCode.NotFound);

        // the operation: the total, the ranking (answers included, marked) and each conversation with its likes
        var report = await GetAsync(operation, "/api/platform/video-likes");
        Assert.Equal(4, report.GetProperty("commentLikes").GetInt32());
        Assert.Equal(2, report.GetProperty("comments").GetInt32());
        Assert.Equal(1, report.GetProperty("replies").GetInt32());
        // every company side by side, the one with nothing written too; only for the operation
        var companies = (await GetAsync(operation, "/api/platform/comments")).EnumerateArray().ToArray();
        Assert.Equal(2, Assert.Single(companies, item => item.GetProperty("id").GetGuid() == SipatOnlineApiFactory.DefaultTenantId).GetProperty("comments").GetInt32());
        var silent = Assert.Single(companies, item => item.GetProperty("name").GetString() == "Outra Empresa");
        Assert.Equal((0, 0, true), (silent.GetProperty("comments").GetInt32(), silent.GetProperty("reported").GetInt32(), silent.GetProperty("enabled").GetBoolean()));
        await GetAsync(other, "/api/platform/comments", HttpStatusCode.NotFound);
        var ranking = report.GetProperty("topComments").EnumerateArray().ToArray();
        Assert.Equal(3, ranking.Length);
        Assert.Equal("Usem o protetor auricular", ranking[0].GetProperty("body").GetString());
        Assert.Equal(2, ranking[0].GetProperty("likes").GetInt32());
        Assert.False(ranking[0].GetProperty("answer").GetBoolean());
        Assert.True(Assert.Single(ranking, item => item.GetProperty("body").GetString() == "Sempre!").GetProperty("answer").GetBoolean());
        Assert.False(string.IsNullOrEmpty(ranking[0].GetProperty("video").GetString()));
        string reference;
        await using (var scope = factory.Services.CreateAsyncScope())
            reference = (await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().VideoComments.AsNoTracking().FirstAsync()).VideoReference;
        var conversation = await GetAsync(operation, $"/api/platform/video-likes/conversation?reference={Uri.EscapeDataString(reference)}");
        var thread = Assert.Single(conversation.GetProperty("comments").EnumerateArray(), item => item.GetProperty("body").GetString() == "Usem o protetor auricular");
        Assert.Equal(2, thread.GetProperty("likes").GetInt32());
        Assert.Equal(1, Assert.Single(thread.GetProperty("replies").EnumerateArray()).GetProperty("likes").GetInt32());

        // a comment taken back: its answers leave the sight with it, and neither is liked nor counted any more
        await SendAsync(ana, $"/api/learning/comments/{first}/remove", new { }, expected: HttpStatusCode.NoContent);
        await SendAsync(ana, $"/api/learning/comments/{reply}/like", new { liked = true }, HttpMethod.Put, HttpStatusCode.NotFound);
        await SendAsync(beto, $"/api/learning/comments/{first}/like", new { liked = false }, HttpMethod.Put, HttpStatusCode.NotFound);
        // (the operation's view is kept for a few seconds: the company filter asks it fresh)
        report = await GetAsync(operation, $"/api/platform/video-likes?companyId={SipatOnlineApiFactory.DefaultTenantId}");
        Assert.Equal(1, report.GetProperty("commentLikes").GetInt32());
        Assert.Equal(0, report.GetProperty("replies").GetInt32());
        Assert.Equal("Bom lembrete", Assert.Single(report.GetProperty("topComments").EnumerateArray()).GetProperty("body").GetString());

        // a serious report hides a comment at once: it cannot be liked while it is out of sight
        await SendAsync(beto, $"/api/learning/comments/{second}/report", new { category = "racismo" }, expected: HttpStatusCode.NoContent);
        await SendAsync(ana, $"/api/learning/comments/{second}/like", new { liked = true }, HttpMethod.Put, HttpStatusCode.NotFound);

        // the time that erases the comments takes their likes, except what is kept as evidence
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            await new CommentRetention(db, new ChatOptions()).PurgeAsync(DateTimeOffset.UtcNow.AddDays(181), CancellationToken.None);
            var left = await db.VideoComments.AsNoTracking().Select(item => item.Id).ToListAsync();
            Assert.Equal(second, Assert.Single(left));
            Assert.All(await db.CommentLikes.AsNoTracking().ToListAsync(), item => Assert.Equal(second, item.CommentId));
        }
    }

    private static async Task<(Guid TrackId, Guid LessonId)> FirstLessonAsync(SipatOnlineApiFactory factory, Guid training)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var track = await db.LearningTracks.AsNoTracking().Where(item => item.SipatEventId == training).OrderBy(item => item.DayPosition).FirstAsync();
        var lesson = await db.LearningLessons.AsNoTracking().Where(item => item.RevisionId == track.CurrentRevisionId).OrderBy(item => item.Position).FirstAsync();
        return (track.Id, lesson.Id);
    }

    /// <summary>What publishing a day again does to a lesson nobody started: the same video, in a new row.</summary>
    private static async Task<Guid> RenewLessonAsync(SipatOnlineApiFactory factory, Guid lessonId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var old = await db.LearningLessons.SingleAsync(item => item.Id == lessonId);
        db.LearningLessons.Remove(old);
        await db.SaveChangesAsync();
        var renewed = new LearningLessonEntity
        {
            Id = Guid.NewGuid(),
            TenantId = old.TenantId,
            TrackId = old.TrackId,
            RevisionId = old.RevisionId,
            Title = old.Title,
            Position = old.Position,
            ProviderAssetReference = old.ProviderAssetReference,
            DurationMilliseconds = old.DurationMilliseconds
        };
        db.LearningLessons.Add(renewed);
        await db.SaveChangesAsync();
        return renewed.Id;
    }

    private static async Task<HttpClient> SignInAsync(SipatOnlineApiFactory factory, string login, string password = "SenhaInicial123", string host = "integration-test.localhost")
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

    private static async Task<JsonElement> GetAsync(HttpClient client, string path, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await client.GetAsync(path);
        return await ReadAsync(response, expected);
    }

    private static async Task<JsonElement> SendAsync(HttpClient client, string path, object body, HttpMethod? method = null, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    private static async Task<string?> CodeAsync(HttpClient client, string path, object body, HttpMethod method, HttpStatusCode expected) =>
        (await SendAsync(client, path, body, method, expected)).GetProperty("code").GetString();

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
