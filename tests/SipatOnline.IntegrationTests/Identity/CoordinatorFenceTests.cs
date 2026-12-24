using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// Through the addresses a coordinator may use, nothing of another unit is read or changed, and their chat is of their
/// groups.
/// </summary>
public sealed class CoordinatorFenceTests : CoordinatorFence
{
    [DockerFact]
    public async Task NothingOfAnotherUnitIsRead()
    {
        await using var scenario = await CoordinatorScenario.StartAsync();
        var hidden = scenario.HiddenIds();
        string[] queries =
        [
            "", $"?unitId={scenario.Serra}", "?unplaced=true", $"?unitId={scenario.Serra}&unplaced=true", "?offset=0&limit=100", "?view=all", "?view=reported", "?view=removed",
            "?view=questions", "?view=closed", $"?trainingId={scenario.Theirs}", $"?linkId={scenario.Link}", $"?q={CoordinatorScenario.Hidden}", $"?subject=video&view=all"
        ];
        var asked = 0;
        foreach (var address in Reads)
        {
            var pattern = address["GET ".Length..];
            foreach (var path in Fills(pattern, scenario))
                foreach (var query in queries)
                {
                    using var answer = await scenario.Cida.GetAsync(path + query);
                    var body = await answer.Content.ReadAsStringAsync();
                    Assert.False(body.Contains(CoordinatorScenario.Hidden, StringComparison.OrdinalIgnoreCase), $"{path}{query} brought: {Around(body, CoordinatorScenario.Hidden)}");
                    foreach (var id in hidden)
                        Assert.False(body.Contains(id, StringComparison.OrdinalIgnoreCase), $"{path}{query} brought {id}: {Around(body, id)}");
                    // what was asked for by its own address, and is of another unit, does not exist
                    if (path != pattern && !Harmless(pattern)) Assert.True(answer.StatusCode == HttpStatusCode.NotFound, $"{path} answered {answer.StatusCode}");
                    else Assert.True(answer.StatusCode != HttpStatusCode.InternalServerError, $"{path}{query} answered {answer.StatusCode}");
                    asked++;
                }
        }

        // beside the administration: the picture of who waits, the certificate of who is not theirs
        Assert.Equal(HttpStatusCode.NotFound, (await scenario.Cida.GetAsync($"/api/signup/pictures/{scenario.Request}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await scenario.Cida.GetAsync($"/api/signup/pictures/{scenario.RequestWithoutUnit}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await scenario.Cida.GetAsync($"/api/signup/pictures/{scenario.Paulo}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await scenario.Cida.GetAsync($"/api/learning/certificates/{scenario.Certificate}/pdf")).StatusCode);
        Assert.True(asked > 400, $"only {asked} answers were read");

        // the cover and the videos of the library are the library's, whoever asks
        static bool Harmless(string pattern) => pattern.Contains("{videoId", StringComparison.Ordinal);
    }

    [DockerFact]
    public async Task NothingOfAnotherUnitChanges()
    {
        await using var scenario = await CoordinatorScenario.StartAsync();
        var before = await scenario.OthersAsync();
        foreach (var (address, path, body, refused) in Tries(scenario))
        {
            var method = new HttpMethod(address.Split(' ')[0]);
            using var answer = await CoordinatorScenario.RespondAsync(scenario.Cida, method, path, body);
            var text = await answer.Content.ReadAsStringAsync();
            Assert.True((int)answer.StatusCode < 500, $"{method} {path} answered {answer.StatusCode}: {text}");
            if (refused) Assert.False(answer.IsSuccessStatusCode, $"{method} {path} was accepted: {text}");
            // an answer may repeat the login it was sent, and nothing else of them
            if (!JsonSerializer.Serialize(body).Contains(CoordinatorScenario.Hidden, StringComparison.OrdinalIgnoreCase))
                Assert.False(text.Contains(CoordinatorScenario.Hidden, StringComparison.OrdinalIgnoreCase), $"{method} {path} told: {Around(text, CoordinatorScenario.Hidden)}");
            Assert.True(before == await scenario.OthersAsync(), $"{method} {path} changed something of another unit (it answered {answer.StatusCode}: {text})");
        }
    }

    [DockerFact]
    public async Task TheChatIsOfTheirGroups()
    {
        await using var scenario = await CoordinatorScenario.StartAsync();
        await scenario.SendAsync(HttpMethod.Post, "/api/chat/accept", null, HttpStatusCode.NoContent);

        var state = await scenario.GetAsync("/api/chat/state");
        Assert.Equal(["Geral", "Vila Velha"], state.GetProperty("groups").EnumerateArray().Select(item => item.GetProperty("name").GetString()));
        // the report is about a message of the other unit, in the general group
        Assert.Equal(0, state.GetProperty("reports").GetInt32());
        Assert.Equal(0, (await scenario.GetAsync("/api/chat/reports")).GetArrayLength());
        await scenario.GetAsync($"/api/chat/messages?group={scenario.Serra}", HttpStatusCode.NotFound);
        await scenario.SendAsync(HttpMethod.Post, "/api/chat/messages", new { group = scenario.Serra, text = "Oi" }, HttpStatusCode.NotFound);

        // in the general group they read what everyone does, and moderate what the people of their units wrote
        var general = (await scenario.GetAsync("/api/chat/messages?group=geral")).GetProperty("messages").EnumerateArray().ToArray();
        var ofSergio = general.Single(item => item.GetProperty("id").GetInt64() == scenario.GeneralMessage);
        var ofVera = general.Single(item => item.GetProperty("id").GetInt64() == scenario.VerasMessage);
        Assert.False(ofSergio.GetProperty("mayModerate").GetBoolean() || ofSergio.GetProperty("mayMute").GetBoolean());
        Assert.True(ofVera.GetProperty("mayModerate").GetBoolean() && ofVera.GetProperty("mayMute").GetBoolean());
        await scenario.SendAsync(HttpMethod.Post, $"/api/chat/messages/{scenario.GeneralMessage}/remove", new { }, HttpStatusCode.Forbidden);
        await scenario.SendAsync(HttpMethod.Post, $"/api/chat/messages/{scenario.VerasMessage}/remove", new { }, HttpStatusCode.NoContent);
        await scenario.SendAsync(HttpMethod.Post, $"/api/chat/reports/{scenario.ChatReport}/dismiss", new { }, HttpStatusCode.NotFound);
        await scenario.SendAsync(HttpMethod.Put, $"/api/chat/muted/{scenario.Sergio}", new { muted = true }, HttpStatusCode.NotFound);
        await scenario.SendAsync(HttpMethod.Put, $"/api/chat/muted/{scenario.Unplaced}", new { muted = true }, HttpStatusCode.NotFound);
        await scenario.SendAsync(HttpMethod.Put, $"/api/chat/muted/{scenario.Vera}", new { muted = true }, HttpStatusCode.NoContent);
        Assert.Equal([scenario.Vera], (await scenario.GetAsync("/api/chat/muted")).EnumerateArray().Select(item => item.GetProperty("userId").GetGuid()));
        await scenario.GetAsync("/api/chat/audit", HttpStatusCode.Forbidden);
    }

    /// <summary>The address, about what is of the other unit: of its training, of the draft of the company, or of its person.</summary>
    private static IEnumerable<string> Fills(string pattern, CoordinatorScenario scenario)
    {
        if (!pattern.Contains('{')) return [pattern];
        return new[] { scenario.Theirs, scenario.Draft }.Select(training => Fill(pattern, scenario, training)).Distinct();
    }

    private static string Around(string text, string found)
    {
        var at = text.IndexOf(found, StringComparison.OrdinalIgnoreCase);
        return at < 0 ? string.Empty : text[Math.Max(0, at - 80)..Math.Min(text.Length, at + 80)];
    }
}
