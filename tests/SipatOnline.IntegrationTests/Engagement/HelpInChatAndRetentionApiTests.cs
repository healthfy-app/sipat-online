using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// The help inside the chat, and what was asked leaving with its time and going with whoever wrote it.
/// </summary>
public sealed class HelpInChatAndRetentionApiTests : HelpScene
{
    [DockerFact]
    public async Task TheChat_CarriesTheHelp_AlsoWhereItsGroupsAreOff()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await scenario.PersonAsync("ana");
        using var ana = await SignInAsync(scenario.Factory, "ana");
        using var operation = await SignInAsync(scenario.Factory, "platform-operator", "PlatformPassword123", "ops.localhost");
        var company = $"/api/platform/chat/companies/{SipatOnlineApiFactory.DefaultTenantId}";

        // the groups of the chat start off in every company; the help does not depend on them
        var state = await GetAsync(ana, "/api/chat/state");
        Assert.False(state.GetProperty("available").GetBoolean());
        Assert.True(state.GetProperty("help").GetProperty("asks").GetBoolean());
        Assert.False(state.GetProperty("help").GetProperty("answers").GetBoolean());

        // one question says everything that is new, for each side
        var id = (await SendAsync(ana, Mine, new { subject = "video", text = "Não abre" })).GetProperty("id").GetInt64();
        Assert.Equal((0, 0, 1), await HelpAsync(ana));
        Assert.Equal((1, 0, 0), await HelpAsync(scenario.Admin));
        Assert.Equal((1, 0, 0), await HelpAsync(operation));
        await scenario.Send(HttpMethod.Post, $"{Desk}/{id}/messages", new { text = "Abra de novo" });
        Assert.Equal((0, 1, 1), await HelpAsync(ana));
        Assert.Equal((0, 0, 0), await HelpAsync(scenario.Admin));
        var support = (await scenario.Send(HttpMethod.Post, Support, new { subject = "conteudo", text = "O vídeo não abre" })).GetProperty("id").GetInt64();
        await SendAsync(operation, $"{Operation}/{support}/messages", new { text = "Corrigido" });
        Assert.Equal((0, 1, 1), await HelpAsync(scenario.Admin));
        // what the operation itself answered is no news for it
        Assert.Equal((0, 0, 1), await HelpAsync(operation));
        var administration = (await scenario.Get("/api/chat/state")).GetProperty("help");
        Assert.True(administration.GetProperty("answers").GetBoolean());
        Assert.False(administration.GetProperty("asks").GetBoolean());

        // the operation turns the people's requests of a company off: they ask no more, and the support goes on
        Assert.True((await CompanyAsync()).GetProperty("help").GetBoolean());
        await SendAsync(operation, $"{company}/help", new { enabled = false }, HttpMethod.Put, HttpStatusCode.NoContent);
        Assert.False((await CompanyAsync()).GetProperty("help").GetBoolean());
        Assert.False((await GetAsync(ana, "/api/chat/state")).GetProperty("help").GetProperty("asks").GetBoolean());
        Assert.Equal("help.unavailable", await CodeAsync(ana, Mine, new { subject = "video", text = "Oi" }, HttpStatusCode.Forbidden));
        await GetAsync(ana, "/api/help", HttpStatusCode.Forbidden);
        await SendAsync(ana, $"{Mine}/{id}/messages", new { text = "Oi" }, expected: HttpStatusCode.Forbidden);
        await scenario.Get($"{Desk}/{id}");
        await scenario.Send(HttpMethod.Post, Support, new { subject = "plano", text = "Outro assunto" });
        await SendAsync(operation, $"{company}/help", new { enabled = true }, HttpMethod.Put, HttpStatusCode.NoContent);
        Assert.Equal((0, 1, 1), await HelpAsync(ana));

        // only the operation decides it
        await SendAsync(scenario.Admin, $"{company}/help", new { enabled = false }, HttpMethod.Put, HttpStatusCode.NotFound);

        // with the groups on, everything is there together
        await SendAsync(operation, company, new { enabled = true }, HttpMethod.Put, HttpStatusCode.NoContent);
        state = await GetAsync(ana, "/api/chat/state");
        Assert.True(state.GetProperty("available").GetBoolean());
        Assert.Equal("geral", state.GetProperty("groups")[0].GetProperty("id").GetString());
        Assert.Equal(1, state.GetProperty("help").GetProperty("unread").GetInt32());

        async Task<(int Waiting, int Unread, int Open)> HelpAsync(HttpClient client)
        {
            var help = (await GetAsync(client, client == operation ? "/api/admin/chat/state" : "/api/chat/state")).GetProperty("help");
            return (help.GetProperty("waiting").GetInt32(), help.GetProperty("unread").GetInt32(), help.GetProperty("open").GetInt32());
        }

        async Task<JsonElement> CompanyAsync() =>
            (await GetAsync(operation, "/api/platform/chat/companies")).EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == SipatOnlineApiFactory.DefaultTenantId);
    }

    [DockerFact]
    public async Task WhatWasAsked_LeavesWithItsTime_AndEachOneTakesWhatTheyWrote()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await scenario.PersonAsync("ana");
        using var ana = await SignInAsync(scenario.Factory, "ana");
        using var operation = await SignInAsync(scenario.Factory, "platform-operator", "PlatformPassword123", "ops.localhost");
        var answered = (await SendAsync(ana, Mine, new { subject = "video", text = "O vídeo sigiloso não abre" })).GetProperty("id").GetInt64();
        await scenario.Send(HttpMethod.Post, $"{Desk}/{answered}/messages", new { text = "Resposta sigilosa" });
        var waiting = (await SendAsync(ana, Mine, new { subject = "jogo", text = "Outro pedido" })).GetProperty("id").GetInt64();
        await scenario.Send(HttpMethod.Post, Support, new { subject = "certificado", text = "Suporte sigiloso", originId = answered });
        await SendAsync(operation, Faq, new { question = "Oi?", answer = "Oi.", subject = "video", audience = "everyone", published = true, sourceRequestId = answered });
        await SendAsync(ana, $"{Mine}/{waiting}/close", new { });
        await SendAsync(ana, $"{Mine}/{waiting}/messages", new { text = "De novo" });

        // each one takes what they wrote, and not what the other side did
        var mine = (await GetAsync(ana, "/api/privacy/my-data")).GetProperty("pedidosDeAjuda").EnumerateArray().ToArray();
        Assert.Equal(["O vídeo sigiloso não abre", "Outro pedido", "De novo"], mine.Select(item => item.GetProperty("texto").GetString()!).ToArray());
        Assert.Equal("Vídeo", mine[0].GetProperty("assunto").GetString());
        var theirs = (await scenario.Get("/api/privacy/my-data")).GetProperty("pedidosDeAjuda").EnumerateArray().Select(item => item.GetProperty("texto").GetString()!).ToArray();
        Assert.Equal(["Resposta sigilosa", "Suporte sigiloso"], theirs);
        using (var pdf = await ana.GetAsync("/api/privacy/my-data.pdf"))
            Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);

        await using var scope = scenario.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        // who did what, and never what was said
        var audit = await db.AuditEntries.AsNoTracking().Where(item => item.Action.StartsWith("help.")).ToListAsync();
        Assert.Superset(new HashSet<string> { "help.request.opened", "help.request.answered", "help.request.closed", "help.support.opened", "help.faq.saved" },
            audit.Select(item => item.Action).ToHashSet());
        Assert.DoesNotContain(audit, item => item.SubjectId.Contains("sigilos", StringComparison.Ordinal));

        // answered and quiet for ten days, it is over; what waits for an answer goes on waiting
        Assert.Equal(0, await new HelpRetention(db, new HelpOptions()).PurgeAsync(DateTimeOffset.UtcNow.AddDays(11), CancellationToken.None));
        Assert.Equal("closed", (await GetAsync(ana, $"{Mine}/{answered}")).GetProperty("status").GetString());
        Assert.Equal("waiting", (await GetAsync(ana, $"{Mine}/{waiting}")).GetProperty("status").GetString());
        // a year after the last word it is deleted, with all that was said; the question that came out of it stays
        Assert.Equal(3, await new HelpRetention(db, new HelpOptions()).PurgeAsync(DateTimeOffset.UtcNow.AddDays(366), CancellationToken.None));
        Assert.Empty(await db.HelpRequests.AsNoTracking().ToListAsync());
        Assert.Empty(await db.HelpMessages.AsNoTracking().ToListAsync());
        Assert.Single(await db.HelpArticles.AsNoTracking().ToListAsync());
    }
}
