using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Domain.Draws;
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

namespace SipatOnline.IntegrationTests.Learning.Draws;

/// <summary>The prize draw of a training, by hand and at its hour, with more than one person (or server) at it.</summary>
public sealed class DrawApiTests
{
    private const string Draws = "/api/admin/draws";

    [DockerFact]
    public async Task By_hand_one_goes_at_a_time_and_each_round_ends_once()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var training = await WithTwoPeopleAsync(scenario);
        Task<JsonElement> StartAsync(HttpStatusCode expected = HttpStatusCode.Created) => scenario.Send(HttpMethod.Post, Draws,
            new { sipatEventId = training, mode = "Company", rule = "Everyone", chances = "One", prizes = 2 }, expected);

        // two people start it together: one is told that the other did
        JsonElement started = default, refused = default;
        var turn = $"sipat.draws:{training:D}";
        await InLine.RunAsync(scenario.Factory, $"SELECT pg_advisory_xact_lock(hashtextextended({turn}, 0))",
            async () => started = await StartAsync(),
            async () => refused = await StartAsync(HttpStatusCode.Conflict));
        AssertRefused(refused, DrawErrors.AlreadyDrawn);
        Assert.Equal((2, 2), (started.GetProperty("people").GetInt32(), started.GetProperty("rounds").GetArrayLength()));
        Task<JsonElement> DoAsync(string what, HttpStatusCode expected = HttpStatusCode.OK) =>
            scenario.Send(HttpMethod.Post, $"{Draws}/{Id(started)}/{what}", new { }, expected);

        // two draw the same round together: one winner comes out, and stays when the round is asked for again
        var answers = new ConcurrentBag<HttpStatusCode>();
        async Task PickAsync()
        {
            using var response = await CoordinatorScenario.RespondAsync(scenario.Admin, HttpMethod.Post, $"{Draws}/{Id(started)}/rounds/0/pick", null);
            answers.Add(response.StatusCode);
        }

        await InLine.RunAsync(scenario.Factory, $"""LOCK TABLE learning."PrizeDrawPicks" IN SHARE MODE""", PickAsync, PickAsync);
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], answers.Order());
        var winner = Winner(await scenario.Get($"{Draws}/{Id(started)}"), round: 0);
        Assert.Equal(winner, Winner(await DoAsync("rounds/0/pick"), round: 0));
        AssertRefused(await DoAsync("publish", HttpStatusCode.Conflict), PrizeDrawErrors.Unfinished);

        // the other one is not there to take the second prize, and nobody else is left: the round ends without a winner. An
        // absence that does not say whose it is, or of who is not the winner of the round, marks nobody
        var other = Winner(await DoAsync("rounds/1/pick"), round: 1);
        Assert.NotEqual(winner, other);
        AssertRefused(await DoAsync("rounds/1/pick?absent=true", HttpStatusCode.BadRequest), DrawErrors.AbsentUnknown);
        Assert.Equal(other, Winner(await DoAsync($"rounds/1/pick?absent=true&personId={winner}"), round: 1));
        AssertRefused(await DoAsync($"rounds/1/pick?absent=true&personId={other}", HttpStatusCode.Conflict), PrizeDrawErrors.NobodyLeft);
        Assert.True((await DoAsync("rounds/1/skip")).GetProperty("rounds")[1].GetProperty("skipped").GetBoolean());
        Assert.Equal("Published", (await DoAsync("publish")).GetProperty("status").GetString());
        AssertRefused(await DoAsync("cancel", HttpStatusCode.Conflict), DrawErrors.Closed);
        Assert.Equal([false, true], new[] { await WonAsync(scenario, "ana", winners: 1), await WonAsync(scenario, "bia", winners: 1) }.Order());

        // that one ended, the training takes another; and the history has what was done, not what was refused
        started = await StartAsync();
        await DoAsync("cancel", HttpStatusCode.NoContent);
        Assert.Equal(["learning.draw.cancelled", "learning.draw.published", "learning.draw.started", "learning.draw.started"], await HistoryAsync(scenario));
    }

    [DockerFact]
    public async Task Set_ahead_it_is_drawn_once_at_its_hour()
    {
        var clock = new StoppableClock();
        await using var scenario = await TrainingAudienceScenario.StartAsync(clock);
        var set = await SetAheadAsync(scenario, await WithTwoPeopleAsync(scenario));
        Assert.Equal("Scheduled", set.GetProperty("status").GetString());
        var draw = Id(set);
        // the one of a training that is deleted takes the list from nobody
        var gone = await scenario.TrainingAsync("Excluído");
        await scenario.LaunchAsync(gone);
        await SetAheadAsync(scenario, gone);
        await scenario.Send(HttpMethod.Delete, $"/api/admin/sipats/{gone}", new { }, HttpStatusCode.NoContent);

        // before its hour nobody draws it; at its hour, every server that looks at the clock tries, and one does it. The
        // server of the test looks too, by itself: the draw is held before the hour comes, so none gets there unseen
        await TurnAsync();
        await InLine.RunAsync(scenario.Factory, $"""SELECT 1 FROM learning."PrizeDraws" WHERE "Id" = {draw} FOR UPDATE""",
            () =>
            {
                clock.GoTo(set.GetProperty("scheduledAt").GetDateTimeOffset());
                return TurnAsync();
            },
            TurnAsync);

        var (status, winners) = await QueryAsync(scenario, async db => (
            await db.PrizeDraws.Where(item => item.Id == draw).Select(item => item.Status).SingleAsync(),
            await db.PrizeDrawPicks.Where(pick => pick.DrawId == draw).Select(pick => pick.ParticipantId).ToListAsync()));
        Assert.Equal(((int)DrawStatus.Published, 2, 2), (status, winners.Count, winners.Distinct().Count()));
        Assert.Equal(["learning.draw.drawn_on_time", "learning.draw.scheduled", "learning.draw.scheduled"], await HistoryAsync(scenario));
        Assert.True(await WonAsync(scenario, "ana", winners: 2));

        async Task TurnAsync()
        {
            await using var scope = scenario.Factory.Services.CreateAsyncScope();
            var (_, _, failed) = await scope.ServiceProvider.GetRequiredService<ScheduledDrawRunner>().RunDueAsync(CancellationToken.None);
            Assert.Empty(failed);
        }
    }

    /// <summary>The other company has the draw on too: what keeps it out is whose the draw is, and not its plan.</summary>
    [DockerFact]
    public async Task Another_company_neither_sees_nor_touches_the_draw()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var running = Id(await scenario.Send(HttpMethod.Post, Draws, new
        {
            sipatEventId = await WithTwoPeopleAsync(scenario),
            mode = "Company",
            rule = "Everyone",
            chances = "One",
            prizeNames = new[] { "Bicicleta" },
            prizePhotos = new[] { Convert.ToBase64String(PngPicture.Noise(20, 20)) }
        }, HttpStatusCode.Created));
        var next = await scenario.TrainingAsync("Outro treinamento");
        await scenario.LaunchAsync(next);
        var ahead = Id(await SetAheadAsync(scenario, next));
        await using var other = await scenario.OtherCompanyAsync("outra", "Outra");
        await TurnOnAsync(other);

        string[] seen = [$"{Draws}/{running}", $"{Draws}/{running}/live", $"{Draws}/{running}/record", $"{Draws}/{running}/prizes/1/photo", $"{Draws}/{ahead}"];
        string[] told = [$"/api/learning/draws/{running}/live", $"/api/learning/draws/{running}/prizes/1/photo"];
        foreach (var path in seen) Assert.Equal(HttpStatusCode.OK, await StatusOf(scenario.Admin, path));
        foreach (var path in seen.Concat(told)) Assert.Equal((path, HttpStatusCode.NotFound), (path, await StatusOf(other.Admin, path)));

        foreach (var what in new[] { "rounds/0/pick", "rounds/0/skip", "publish", "cancel" })
            AssertRefused(await other.Send(HttpMethod.Post, $"{Draws}/{running}/{what}", new { }, HttpStatusCode.NotFound), DrawErrors.NotFound);
        AssertRefused(await other.Send(HttpMethod.Delete, $"{Draws}/schedule/{ahead}", new { }, HttpStatusCode.NotFound), DrawErrors.NotFound);

        var kept = await scenario.Get($"{Draws}/{running}");
        Assert.Equal(("Running", JsonValueKind.Null), (kept.GetProperty("status").GetString(), kept.GetProperty("rounds")[0].GetProperty("winner").ValueKind));
        Assert.Equal("Scheduled", (await scenario.Get($"{Draws}/{ahead}")).GetProperty("status").GetString());
        Assert.Empty((await other.Get("/api/learning/draws")).EnumerateArray());
    }

    /// <summary>The company with the draw on, and a training only two people have: the administrator is a collaborator too, and has what everybody has.</summary>
    private static async Task<Guid> WithTwoPeopleAsync(TrainingAudienceScenario scenario)
    {
        await TurnOnAsync(scenario);
        var unit = await scenario.UnitAsync("Matriz");
        await scenario.PersonAsync("ana", unit);
        await scenario.PersonAsync("bia", unit);
        var training = await scenario.TrainingAsync("SIPAT", 2, (unit, null));
        await scenario.LaunchAsync(training);
        return training;
    }

    private static Task TurnOnAsync(TrainingAudienceScenario scenario) => QueryAsync(scenario, db => db.Tenants
        .Where(company => company.Id == scenario.TenantId).ExecuteUpdateAsync(set => set.SetProperty(company => company.DrawEnabled, true)));

    /// <summary>A draw of two prizes on the second day of the training, tomorrow, at noon.</summary>
    private static async Task<JsonElement> SetAheadAsync(TrainingAudienceScenario scenario, Guid training) =>
        await scenario.Send(HttpMethod.Post, $"{Draws}/schedule", new
        {
            sipatEventId = training,
            name = "Sorteio do segundo dia",
            dayId = Id((await scenario.Get($"/api/admin/sipats/{training}/plan"))[1]),
            time = "12:00",
            mode = "Company",
            rule = "Everyone",
            chances = "One",
            prizeNames = new[] { "Bicicleta", "Capacete" }
        });

    /// <summary>Whether the person won, on their own page, where the draw is published with this many winners.</summary>
    private static async Task<bool> WonAsync(TrainingAudienceScenario scenario, string login, int winners)
    {
        using var person = await scenario.SignInAsync(login);
        var card = Assert.Single((await Get(person, "/api/learning/draws")).EnumerateArray());
        Assert.Equal(("Published", winners), (card.GetProperty("stage").GetString(), card.GetProperty("winners").GetArrayLength()));
        return card.GetProperty("won").GetBoolean();
    }

    private static Guid Winner(JsonElement draw, int round) => draw.GetProperty("rounds")[round].GetProperty("winner").GetProperty("personId").GetGuid();

    private static void AssertRefused(JsonElement answer, DomainError error) => CatalogCalls.AssertRefused(answer, error.Code, error.Message);

    private static async Task<IReadOnlyList<string>> HistoryAsync(TrainingAudienceScenario scenario) =>
        await QueryAsync(scenario, db => db.AuditEntries.Where(entry => entry.Action.StartsWith("learning.draw."))
            .Select(entry => entry.Action).OrderBy(action => action).ToListAsync());
}
