using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// The company moderates its comments and can turn them off.
/// </summary>
public sealed class CommentModerationApiTests : VideoCommentScene
{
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
}
