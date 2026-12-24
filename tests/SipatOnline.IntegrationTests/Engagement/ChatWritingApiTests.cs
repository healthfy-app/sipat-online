using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// What people do in the chat is kept once and whole, however many taps or tabs ask for it at the same moment: who comes
/// second finds it done and is answered as done, never with an error.
/// </summary>
public sealed class ChatWritingApiTests
{
    private const string Messages = "/api/chat/messages";

    [DockerFact]
    public async Task WhatIsAskedTwiceAtTheSameMoment_IsDoneOnce()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var anaId = await scenario.PersonAsync("ana");
        await scenario.PersonAsync("beto");
        using var ana = await scenario.SignInAsync("ana");
        using var beto = await scenario.SignInAsync("beto");
        using var operation = await scenario.OperationAsync();
        await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"/api/platform/chat/companies/{scenario.TenantId}", new { enabled = true }, HttpStatusCode.NoContent);
        await AtOnceAsync(ana, HttpMethod.Post, "/api/chat/accept", new { });
        await AtOnceAsync(beto, HttpMethod.Post, "/api/chat/accept", new { });

        // each message goes with the read mark of who wrote it, which ends at the newest one whatever the order they arrive in
        var sent = (await AtOnceAsync(ana, HttpMethod.Post, Messages, Said("Bom dia"), HttpStatusCode.OK))
            .Select(message => message.GetProperty("id").GetInt64()).Order().ToArray();
        var newest = sent[^1];
        Assert.Equal(sent.Length, sent.Distinct().Count());
        await using (var scope = scenario.Factory.Services.CreateAsyncScope())
        {
            var mark = Assert.Single(await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().ChatReads.AsNoTracking().ToListAsync());
            Assert.Equal((anaId, newest), (mark.UserId, mark.LastReadId));
        }

        // an older tab does not bring back what was read
        Assert.Equal(sent.Length, await UnreadAsync(beto));
        await AtOnceAsync(beto, HttpMethod.Post, "/api/chat/read", new { group = "geral", lastId = newest });
        await AtOnceAsync(beto, HttpMethod.Post, "/api/chat/read", new { group = "geral", lastId = sent[0] });
        Assert.Equal(0, await UnreadAsync(beto));

        // a serious report takes the message out of sight until the moderation looks at it; nobody reports what they wrote
        await AtOnceAsync(beto, HttpMethod.Post, $"{Messages}/{newest}/report", new { category = "racismo" });
        Assert.Null(await BodyAsync(beto, newest));
        Assert.Equal("chat.forbidden", await RefusedAsync(ana, HttpMethod.Post, $"{Messages}/{newest}/report", new { category = "outro" }));
        var report = Assert.Single((await scenario.Get("/api/chat/reports")).EnumerateArray()).GetProperty("id").GetGuid();
        await AtOnceAsync(scenario.Admin, HttpMethod.Post, $"/api/chat/reports/{report}/dismiss", new { });
        Assert.Equal("Bom dia", await BodyAsync(beto, newest));

        // silenced and let back; nobody silences themselves
        await AtOnceAsync(scenario.Admin, HttpMethod.Put, $"/api/chat/muted/{anaId}", new { muted = true });
        Assert.Equal("chat.muted", await RefusedAsync(ana, HttpMethod.Post, Messages, Said("Oi")));
        Assert.Equal("chat.forbidden", await RefusedAsync(scenario.Admin, HttpMethod.Put, $"/api/chat/muted/{await scenario.RootAsync()}", new { muted = true }));
        await AtOnceAsync(scenario.Admin, HttpMethod.Put, $"/api/chat/muted/{anaId}", new { muted = false });

        // a word blocked twice enters once, and the list kept in memory is read again at once
        var words = await AtOnceAsync(operation, HttpMethod.Post, "/api/platform/chat/words", new { words = new[] { "bobagem" } }, HttpStatusCode.OK);
        Assert.Equal(1, words.Sum(entered => entered.GetArrayLength()));
        Assert.Equal("chat.word.blocked", await RefusedAsync(ana, HttpMethod.Post, Messages, Said("que bobagem"), HttpStatusCode.UnprocessableEntity));

        // and the history has one line for each thing that was done
        var acts = (await scenario.Get("/api/chat/audit")).EnumerateArray().CountBy(line => line.GetProperty("action").GetString()!).ToDictionary();
        Assert.Equal(2, acts["chat.notice.accepted"]);
        foreach (var act in new[] { "chat.message.reported", "chat.report.dismissed", "chat.person.muted", "chat.person.unmuted", "chat.message.blocked" })
            Assert.Equal(1, acts[act]);
    }

    private static object Said(string text) => new { group = "geral", text };

    /// <summary>The same request four times at the same moment, each one answered as expected.</summary>
    private static Task<JsonElement[]> AtOnceAsync(HttpClient client, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.NoContent) =>
        Task.WhenAll(Enumerable.Range(0, 4).Select(_ => TrainingAudienceScenario.SendAs(client, method, path, body, expected)));

    private static async Task<string?> RefusedAsync(HttpClient client, HttpMethod method, string path, object body, HttpStatusCode expected = HttpStatusCode.Forbidden) =>
        (await TrainingAudienceScenario.SendAs(client, method, path, body, expected)).GetProperty("code").GetString();

    private static async Task<int> UnreadAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/chat/state")).GetProperty("groups")[0].GetProperty("unread").GetInt32();

    private static async Task<string?> BodyAsync(HttpClient client, long id) =>
        (await client.GetFromJsonAsync<JsonElement>($"{Messages}?group=geral")).GetProperty("messages").EnumerateArray()
            .Single(message => message.GetProperty("id").GetInt64() == id).GetProperty("body").GetString();
}
