using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Engagement;

public sealed class VideoCommentApiTests
{
    [DockerFact]
    public async Task Comments_BelongToTheVideoOfTheTraining_AndOnlyWhoHasItReachesThem()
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
        var comments = $"/api/learning/tracks/{trackId}/lessons/{lessonId}/comments";
        using var ana = await SignInAsync(factory, "ana");
        using var beto = await SignInAsync(factory, "beto");
        using var carla = await SignInAsync(factory, "carla");

        var empty = await GetAsync(ana, comments);
        Assert.True(empty.GetProperty("available").GetBoolean());
        Assert.Equal(0, empty.GetProperty("total").GetInt32());

        // written, read by a colleague, answered; an answer to an answer joins the same conversation
        var first = await SendAsync(ana, comments, new { text = "  Muito bom o conteúdo  " });
        var firstId = first.GetProperty("id").GetInt64();
        Assert.Equal("Muito bom o conteúdo", first.GetProperty("body").GetString());
        Assert.Equal(firstId, (await SendAsync(ana, comments, new { text = "Muito bom o conteúdo" })).GetProperty("id").GetInt64());
        var reply = await SendAsync(beto, comments, new { text = "Concordo", parentId = firstId });
        await SendAsync(ana, comments, new { text = "Valeu", parentId = reply.GetProperty("id").GetInt64() });
        var page = await GetAsync(beto, comments);
        Assert.Equal(1, page.GetProperty("total").GetInt32());
        var shown = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal("ana", shown.GetProperty("author").GetString());
        Assert.False(shown.GetProperty("mine").GetBoolean());
        Assert.Equal(2, shown.GetProperty("replyCount").GetInt32());
        Assert.Equal(["Concordo", "Valeu"], shown.GetProperty("replies").EnumerateArray().Select(item => item.GetProperty("body").GetString()));
        Assert.Equal(2, (await GetAsync(beto, $"/api/learning/comments/{firstId}/replies")).GetArrayLength());

        // each person's own page depends on nothing else: the chat of this company is off
        var profile = await GetAsync(ana, "/api/profile");
        Assert.Equal("ana", profile.GetProperty("name").GetString());
        Assert.Equal("Fábrica", profile.GetProperty("unit").GetString());
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("picture").ValueKind);

        // what is refused, and why
        Assert.Equal("comments.empty", await CodeAsync(ana, comments, new { text = " ​ " }, HttpStatusCode.BadRequest));
        Assert.Equal("comments.too_long", await CodeAsync(ana, comments, new { text = string.Concat(Enumerable.Repeat("ab", 501)) }, HttpStatusCode.BadRequest));
        Assert.Equal("comments.unsafe", await CodeAsync(ana, comments, new { text = "veja em www.golpe.com" }, HttpStatusCode.UnprocessableEntity));
        Assert.Equal("comments.not_found", await CodeAsync(ana, comments, new { text = "Oi", parentId = 999_999 }, HttpStatusCode.NotFound));
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");
        await SendAsync(operation, "/api/platform/chat/words", new { words = new[] { "bobagem" } });
        Assert.Equal("comments.word.blocked", await CodeAsync(beto, comments, new { text = "que b0b4gem" }, HttpStatusCode.UnprocessableEntity));

        // a colleague of the same company without the training, and someone of another company, reach nothing of it
        await SendAsync(operation, "/api/platform/companies",
            new CreateTenantRequest("outra-empresa", "Outra Empresa", "outra-admin", "Admin Outra", "AdminPassword123", "Diamante"), expected: HttpStatusCode.Created);
        using var other = await SignInAsync(factory, "outra-admin", "AdminPassword123", "outra-empresa.localhost");
        foreach (var outsider in new[] { carla, other })
        {
            await GetAsync(outsider, comments, HttpStatusCode.NotFound);
            await GetAsync(outsider, $"/api/learning/comments/{firstId}/replies", HttpStatusCode.NotFound);
            await SendAsync(outsider, comments, new { text = "Oi" }, expected: HttpStatusCode.NotFound);
            await SendAsync(outsider, $"/api/learning/comments/{firstId}/report", new { category = "racismo" }, expected: HttpStatusCode.NotFound);
            await SendAsync(outsider, $"/api/learning/comments/{firstId}/remove", new { }, expected: HttpStatusCode.NotFound);
        }

        await SendAsync(other, $"/api/admin/comments/{firstId}/remove", new { }, expected: HttpStatusCode.NotFound);
        Assert.Empty((await GetAsync(other, "/api/admin/comments")).GetProperty("items").EnumerateArray());
        await GetAsync(ana, "/api/admin/comments", HttpStatusCode.Forbidden);

        // the day published again gives the lesson another id: the comments are still under the video
        var renewed = await RenewLessonAsync(factory, lessonId);
        comments = $"/api/learning/tracks/{trackId}/lessons/{renewed}/comments";
        Assert.Equal(1, (await GetAsync(ana, comments)).GetProperty("total").GetInt32());

        // the comments are Diamante's: on another plan nobody reads or writes them, and they are back with the plan
        await SetPlanAsync(factory, CompanyPlan.Ouro);
        Assert.False((await GetAsync(ana, comments)).GetProperty("available").GetBoolean());
        await SendAsync(ana, comments, new { text = "Alguém aí?" }, expected: HttpStatusCode.Forbidden);
        await scenario.Send(HttpMethod.Put, "/api/admin/comments/settings", new { enabled = true }, HttpStatusCode.Forbidden);
        await SetPlanAsync(factory, CompanyPlan.Diamante);
        Assert.Equal(1, (await GetAsync(ana, comments)).GetProperty("total").GetInt32());

        // only the author takes their own words back; the answers go with the comment
        await SendAsync(beto, $"/api/learning/comments/{firstId}/remove", new { }, expected: HttpStatusCode.Forbidden);
        await SendAsync(ana, $"/api/learning/comments/{firstId}/remove", new { }, expected: HttpStatusCode.NoContent);
        Assert.Equal(0, (await GetAsync(beto, comments)).GetProperty("total").GetInt32());
        await GetAsync(beto, $"/api/learning/comments/{firstId}/replies", HttpStatusCode.NotFound);
        var mine = await GetAsync(ana, "/api/privacy/my-data");
        Assert.Contains(mine.GetProperty("comentariosNosVideos").EnumerateArray(), item => item.GetProperty("texto").GetString() == "Muito bom o conteúdo" && item.GetProperty("removido").GetBoolean());

        // a long list comes a page at a time, the newest first
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var model = await db.VideoComments.AsNoTracking().FirstAsync();
            db.VideoComments.AddRange(Enumerable.Range(1, 13).Select(number => new VideoCommentEntity
            {
                TenantId = model.TenantId,
                SipatEventId = model.SipatEventId,
                VideoReference = model.VideoReference,
                VideoTitle = model.VideoTitle,
                AuthorId = model.AuthorId,
                Body = $"Comentário {number}",
                SentAt = DateTimeOffset.UtcNow
            }));
            await db.SaveChangesAsync();
        }

        var newest = await GetAsync(beto, comments);
        Assert.Equal(13, newest.GetProperty("total").GetInt32());
        Assert.True(newest.GetProperty("more").GetBoolean());
        var items = newest.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(10, items.Length);
        var rest = await GetAsync(beto, $"{comments}?before={items[^1].GetProperty("id").GetInt64()}");
        Assert.Equal(3, rest.GetProperty("items").GetArrayLength());
        Assert.False(rest.GetProperty("more").GetBoolean());
    }

    [DockerFact]
    public async Task Company_ModeratesItsComments_AndTurnsThemOff()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        var plant = await scenario.UnitAsync("Fábrica");
        var betoId = await scenario.PersonAsync("beto", plant);
        await scenario.PersonAsync("ana");
        await scenario.PersonAsync("davi");
        var training = await scenario.TrainingAsync("SIPAT", days: 1);
        await scenario.LaunchAsync(training);
        var (trackId, lessonId) = await FirstLessonAsync(factory, training);
        var comments = $"/api/learning/tracks/{trackId}/lessons/{lessonId}/comments";
        using var ana = await SignInAsync(factory, "ana");
        using var beto = await SignInAsync(factory, "beto");
        using var davi = await SignInAsync(factory, "davi");
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");

        // a question waits for the company until someone of it answers; a colleague's answer does not end the wait
        var question = (await SendAsync(ana, comments, new { text = "Posso usar a luva molhada?" })).GetProperty("id").GetInt64();
        await SendAsync(beto, comments, new { text = "Acho que não", parentId = question });
        Assert.Equal(1, (await scenario.Get("/api/admin/comments/attention")).GetProperty("questions").GetInt32());
        var waiting = await scenario.Get("/api/admin/comments?view=questions");
        Assert.Equal(question, Assert.Single(waiting.GetProperty("items").EnumerateArray()).GetProperty("id").GetInt64());
        var answer = await scenario.Send(HttpMethod.Post, $"/api/admin/comments/{question}/replies", new { text = "Não. Troque a luva." });
        Assert.True(answer.GetProperty("fromCompany").GetBoolean());
        Assert.Equal(0, (await scenario.Get("/api/admin/comments/attention")).GetProperty("questions").GetInt32());

        // the operation answers as its team, without a person's name
        await SendAsync(operation, $"/api/admin/comments/{question}/replies", new { text = "Boa pergunta!" });
        var read = Assert.Single((await GetAsync(beto, comments)).GetProperty("items").EnumerateArray());
        Assert.Equal(3, read.GetProperty("replyCount").GetInt32());
        var answers = (await GetAsync(beto, $"/api/learning/comments/{question}/replies")).EnumerateArray().ToArray();
        Assert.True(answers[1].GetProperty("fromCompany").GetBoolean());
        Assert.Equal("Equipe SIPAT Online", answers[2].GetProperty("author").GetString());

        // a serious report hides at once and keeps the evidence; the moderation sees the text and what it is about, never who reported
        var offensive = (await SendAsync(beto, comments, new { text = "Texto ofensivo" })).GetProperty("id").GetInt64();
        await SendAsync(beto, $"/api/learning/comments/{offensive}/report", new { category = "ofensa" }, expected: HttpStatusCode.Forbidden);
        await SendAsync(ana, $"/api/learning/comments/{offensive}/report", new { category = "racismo" }, expected: HttpStatusCode.NoContent);
        Assert.Equal(1, (await GetAsync(davi, comments)).GetProperty("total").GetInt32());
        Assert.Equal(1, (await scenario.Get("/api/admin/comments/attention")).GetProperty("reported").GetInt32());
        var reported = Assert.Single((await scenario.Get("/api/admin/comments?view=reported")).GetProperty("items").EnumerateArray());
        Assert.Equal("Texto ofensivo", reported.GetProperty("body").GetString());
        Assert.True(reported.GetProperty("hidden").GetBoolean());
        Assert.True(reported.GetProperty("preserved").GetBoolean());
        Assert.Equal("Fábrica", reported.GetProperty("unit").GetString());
        Assert.Equal(["racismo"], reported.GetProperty("reports").EnumerateArray().Select(item => item.GetString()));
        Assert.DoesNotContain("ana", reported.GetRawText());

        // kept: it is back, it is no evidence any more, and another report does not hide it again
        await scenario.Send(HttpMethod.Post, $"/api/admin/comments/{offensive}/keep", new { }, HttpStatusCode.NoContent);
        Assert.Equal(2, (await GetAsync(davi, comments)).GetProperty("total").GetInt32());
        await SendAsync(davi, $"/api/learning/comments/{offensive}/report", new { category = "racismo" }, expected: HttpStatusCode.NoContent);
        Assert.Equal(2, (await GetAsync(davi, comments)).GetProperty("total").GetInt32());

        // removed by the moderation: out of sight, the report is over, and the moderation still reads it
        await scenario.Send(HttpMethod.Post, $"/api/admin/comments/{offensive}/remove", new { }, HttpStatusCode.NoContent);
        Assert.Equal(1, (await GetAsync(davi, comments)).GetProperty("total").GetInt32());
        Assert.Equal(0, (await scenario.Get("/api/admin/comments/attention")).GetProperty("reported").GetInt32());
        var removed = Assert.Single((await scenario.Get("/api/admin/comments?view=removed")).GetProperty("items").EnumerateArray());
        Assert.Equal("Texto ofensivo", removed.GetProperty("body").GetString());
        Assert.True(removed.GetProperty("preserved").GetBoolean());

        // silenced: reads, does not write; released, writes again. The participants cannot moderate
        await SendAsync(beto, $"/api/admin/comments/muted/{betoId}", new { muted = false }, HttpMethod.Put, HttpStatusCode.Forbidden);
        await scenario.Send(HttpMethod.Put, $"/api/admin/comments/muted/{betoId}", new { muted = true }, HttpStatusCode.NoContent);
        Assert.True((await GetAsync(beto, comments)).GetProperty("muted").GetBoolean());
        Assert.Equal("comments.muted", await CodeAsync(beto, comments, new { text = "Oi" }, HttpStatusCode.Forbidden));
        Assert.Equal("beto", Assert.Single((await scenario.Get("/api/admin/comments/muted")).EnumerateArray()).GetProperty("name").GetString());
        await scenario.Send(HttpMethod.Put, $"/api/admin/comments/muted/{betoId}", new { muted = false }, HttpStatusCode.NoContent);
        await SendAsync(beto, comments, new { text = "Voltei" });

        // the list follows the unit and the search
        Assert.Equal("Voltei", Assert.Single((await scenario.Get($"/api/admin/comments?unitId={plant}")).GetProperty("items").EnumerateArray()).GetProperty("body").GetString());
        Assert.Single((await scenario.Get("/api/admin/comments?q=LUVA")).GetProperty("items").EnumerateArray());
        Assert.Empty((await scenario.Get("/api/admin/comments?q=100%25")).GetProperty("items").EnumerateArray());

        // only the operation ends a preservation
        await scenario.Send(HttpMethod.Post, $"/api/admin/comments/{offensive}/release", new { }, HttpStatusCode.Forbidden);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            // 181 days later: everything goes with its answers, except what is kept as evidence
            await new CommentRetention(db, new ChatOptions()).PurgeAsync(DateTimeOffset.UtcNow.AddDays(181), CancellationToken.None);
            Assert.Equal(offensive, Assert.Single(await db.VideoComments.AsNoTracking().ToListAsync()).Id);
        }

        await SendAsync(operation, $"/api/admin/comments/{offensive}/release", new { }, expected: HttpStatusCode.NoContent);

        // off: nothing is shown nor written; on again, everything is where it was
        await scenario.Send(HttpMethod.Put, "/api/admin/comments/settings", new { enabled = false });
        Assert.False((await GetAsync(ana, comments)).GetProperty("available").GetBoolean());
        Assert.Equal("comments.unavailable", await CodeAsync(ana, comments, new { text = "Oi" }, HttpStatusCode.Forbidden));
        Assert.False((await scenario.Get("/api/admin/comments")).GetProperty("enabled").GetBoolean());
        await scenario.Send(HttpMethod.Put, "/api/admin/comments/settings", new { enabled = true });
        Assert.True((await GetAsync(ana, comments)).GetProperty("available").GetBoolean());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            await new CommentRetention(db, new ChatOptions()).PurgeAsync(DateTimeOffset.UtcNow.AddDays(181), CancellationToken.None);
            Assert.Empty(await db.VideoComments.AsNoTracking().ToListAsync());
            Assert.Empty(await db.VideoCommentReports.AsNoTracking().ToListAsync());
            // every act of moderation is in the audit, never with what was said
            var audit = await db.AuditEntries.AsNoTracking().Where(item => item.Action.StartsWith("comment")).ToListAsync();
            Assert.Superset(new HashSet<string> { "comment.reported", "comment.kept", "comment.removed", "comment.released", "comments.disabled", "comments.enabled" },
                audit.Select(item => item.Action).ToHashSet());
            Assert.DoesNotContain(audit, item => item.SubjectId.Contains("ofensivo", StringComparison.Ordinal));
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

    private static async Task SetPlanAsync(SipatOnlineApiFactory factory, CompanyPlan plan)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        await db.Tenants.Where(company => company.Id == SipatOnlineApiFactory.DefaultTenantId)
            .ExecuteUpdateAsync(update => update.SetProperty(company => company.Plan, (int)plan));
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
        // the operation calls a company's routes saying which company it is in
        if (client.BaseAddress!.Host == "ops.localhost" && path.StartsWith("/api/admin/", StringComparison.Ordinal))
            request.Headers.Add("X-Sipat-Company", SipatOnlineApiFactory.DefaultTenantId.ToString("D"));
        using var response = await client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    private static async Task<string?> CodeAsync(HttpClient client, string path, object body, HttpStatusCode expected) =>
        (await SendAsync(client, path, body, expected: expected)).GetProperty("code").GetString();

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: expected {expected}, received {response.StatusCode}: {text}");
        if (text.Length == 0) return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }
}
