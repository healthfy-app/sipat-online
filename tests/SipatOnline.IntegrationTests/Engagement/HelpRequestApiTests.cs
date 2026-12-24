using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// A person asks the administration of their own company, the request is checked before it is kept, and nobody else
/// reaches it.
/// </summary>
public sealed class HelpRequestApiTests : HelpScene
{
    [DockerFact]
    public async Task APerson_AsksTheAdministrationOfTheirCompany_AndReadsTheAnswer()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var plant = await scenario.UnitAsync("Fábrica");
        await scenario.PersonAsync("ana", plant);
        using var ana = await SignInAsync(scenario.Factory, "ana");

        var empty = await GetAsync(ana, "/api/help");
        Assert.Empty(empty.GetProperty("requests").EnumerateArray());
        Assert.Equal(0, (await GetAsync(ana, "/api/chat/state")).GetProperty("help").GetProperty("open").GetInt32());

        var asked = await SendAsync(ana, Mine, new { subject = "video", text = "  O vídeo do dia 2 não abre  ", device = "Chrome 142, Android, 412×915" });
        var id = asked.GetProperty("id").GetInt64();
        Assert.Equal("waiting", asked.GetProperty("status").GetString());
        Assert.Equal("O vídeo do dia 2 não abre", Assert.Single(asked.GetProperty("messages").EnumerateArray()).GetProperty("body").GetString());

        // it waits for the administration, with who asked and from where
        Assert.Equal(1, (await scenario.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
        var desk = await scenario.Get($"{Desk}?view=waiting");
        Assert.Equal(1, desk.GetProperty("counts").GetProperty("waiting").GetInt32());
        var row = Assert.Single(desk.GetProperty("items").EnumerateArray());
        Assert.Equal(id, row.GetProperty("id").GetInt64());
        Assert.Equal("ana", row.GetProperty("requester").GetString());
        Assert.Equal("Fábrica", row.GetProperty("unit").GetString());
        Assert.Equal("O vídeo do dia 2 não abre", row.GetProperty("excerpt").GetString());
        Assert.Equal("Chrome 142, Android, 412×915", (await scenario.Get($"{Desk}/{id}")).GetProperty("device").GetString());

        // the answer reaches the person, who sees who gave it, and stays new until it is read
        var answered = await scenario.Send(HttpMethod.Post, $"{Desk}/{id}/messages", new { text = "Feche e abra de novo, por favor." });
        Assert.Equal("answered", answered.GetProperty("status").GetString());
        Assert.Equal(0, (await scenario.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
        Assert.Equal(1, (await GetAsync(ana, "/api/chat/state")).GetProperty("help").GetProperty("unread").GetInt32());
        Assert.True(Assert.Single((await GetAsync(ana, "/api/help")).GetProperty("requests").EnumerateArray()).GetProperty("unread").GetBoolean());
        var thread = await GetAsync(ana, $"{Mine}/{id}");
        var answer = thread.GetProperty("messages").EnumerateArray().Last();
        Assert.Equal("company", answer.GetProperty("side").GetString());
        Assert.Equal("Integration Administrator", answer.GetProperty("author").GetString());
        Assert.False(answer.GetProperty("mine").GetBoolean());
        await SendAsync(ana, $"{Mine}/{id}/read", new { lastId = answer.GetProperty("id").GetInt64() }, expected: HttpStatusCode.NoContent);
        Assert.Equal(0, (await GetAsync(ana, "/api/chat/state")).GetProperty("help").GetProperty("unread").GetInt32());

        // it goes back and forth until one of them ends it, and writing again opens it again
        Assert.Equal("waiting", (await SendAsync(ana, $"{Mine}/{id}/messages", new { text = "Continua igual." })).GetProperty("status").GetString());
        Assert.Equal(1, (await scenario.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
        Assert.Equal("closed", (await SendAsync(ana, $"{Mine}/{id}/close", new { })).GetProperty("status").GetString());
        Assert.Equal(0, (await scenario.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
        Assert.Equal(0, (await GetAsync(ana, "/api/chat/state")).GetProperty("help").GetProperty("open").GetInt32());
        Assert.Equal("waiting", (await SendAsync(ana, $"{Mine}/{id}/messages", new { text = "Voltou a travar." })).GetProperty("status").GetString());
        Assert.Equal("closed", (await scenario.Send(HttpMethod.Post, $"{Desk}/{id}/close", new { })).GetProperty("status").GetString());
        Assert.Equal(1, (await scenario.Get($"{Desk}?view=closed")).GetProperty("counts").GetProperty("closed").GetInt32());
        Assert.Empty((await scenario.Get($"{Desk}?view=waiting")).GetProperty("items").EnumerateArray());

        // an answer after the end is an answer like any other
        Assert.Equal("answered", (await scenario.Send(HttpMethod.Post, $"{Desk}/{id}/messages", new { text = "Trocamos o vídeo." })).GetProperty("status").GetString());
    }

    [DockerFact]
    public async Task NobodyElse_ReachesAPersonsRequest()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        await scenario.PersonAsync("ana");
        await scenario.PersonAsync("beto");
        using var ana = await SignInAsync(factory, "ana");
        using var beto = await SignInAsync(factory, "beto");
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");
        await SendAsync(operation, "/api/platform/companies",
            new CreateTenantRequest("outra-empresa", "Outra Empresa", "outra-admin", "Admin Outra", "AdminPassword123", "Bronze"), expected: HttpStatusCode.Created);
        using var other = await SignInAsync(factory, "outra-admin", "AdminPassword123", "outra-empresa.localhost");
        var id = (await SendAsync(ana, Mine, new { subject = "cadastro", text = "Meu nome está errado" })).GetProperty("id").GetInt64();

        // a colleague
        await GetAsync(beto, $"{Mine}/{id}", HttpStatusCode.NotFound);
        Assert.Equal("help.not_found", await CodeAsync(beto, $"{Mine}/{id}/messages", new { text = "Oi" }, HttpStatusCode.NotFound));
        await SendAsync(beto, $"{Mine}/{id}/read", new { lastId = 1 }, expected: HttpStatusCode.NotFound);
        await SendAsync(beto, $"{Mine}/{id}/close", new { }, expected: HttpStatusCode.NotFound);
        Assert.Empty((await GetAsync(beto, "/api/help")).GetProperty("requests").EnumerateArray());
        foreach (var path in new[] { Desk, $"{Desk}/{id}", Support })
            await GetAsync(beto, path, HttpStatusCode.Forbidden);
        await SendAsync(beto, $"{Desk}/{id}/messages", new { text = "Oi" }, expected: HttpStatusCode.Forbidden);

        // another company's administration, at its own address
        await GetAsync(other, $"{Desk}/{id}", HttpStatusCode.NotFound);
        await SendAsync(other, $"{Desk}/{id}/messages", new { text = "Oi" }, expected: HttpStatusCode.NotFound);
        await SendAsync(other, $"{Desk}/{id}/close", new { }, expected: HttpStatusCode.NotFound);
        Assert.Empty((await GetAsync(other, $"{Desk}?view=all")).GetProperty("items").EnumerateArray());
        // neither as if it were one it asked the operation about
        await GetAsync(other, $"{Support}/{id}", HttpStatusCode.NotFound);
        await scenario.Send(HttpMethod.Post, $"{Support}/{id}/messages", new { text = "Oi" }, HttpStatusCode.NotFound);

        // what the operation sees of every company is the operation's alone
        foreach (var path in new[] { Operation, $"{Operation}/{id}", "/api/platform/help/attention", Faq })
        {
            await GetAsync(ana, path, HttpStatusCode.NotFound);
            await GetAsync(other, path, HttpStatusCode.NotFound);
        }

        // the administration answers on its own side: it does not ask itself for help
        Assert.Equal("help.forbidden", await CodeAsync(scenario.Admin, Mine, new { subject = "video", text = "Oi" }, HttpStatusCode.Forbidden));
        // nor does the operation, which belongs to no company
        await SendAsync(operation, Mine, new { subject = "video", text = "Oi" }, expected: HttpStatusCode.Forbidden);

        // a coordinator asks as anyone of the company, which only the administration answers; and answers who is of their unit
        var serra = await scenario.UnitAsync("Serra");
        var saraId = await scenario.PersonAsync("sara", serra);
        await scenario.PersonAsync("davi", serra);
        await scenario.Send(HttpMethod.Put, $"/api/admin/users/{saraId}/coordination", new { unitIds = new[] { serra } });
        using var sara = await SignInAsync(factory, "sara");
        using var davi = await SignInAsync(factory, "davi");
        await SendAsync(sara, Mine, new { subject = "outro", text = "Como vejo o relatório da unidade?" });
        var asked = (await SendAsync(davi, Mine, new { subject = "video", text = "O vídeo trava" })).GetProperty("id").GetInt64();
        Assert.Equal(3, (await scenario.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
        var help = (await GetAsync(sara, "/api/chat/state")).GetProperty("help");
        Assert.Equal((true, true, false, 1), (help.GetProperty("asks").GetBoolean(), help.GetProperty("answers").GetBoolean(),
            help.GetProperty("support").GetBoolean(), help.GetProperty("waiting").GetInt32()));
        Assert.Equal(asked, Assert.Single((await GetAsync(sara, $"{Desk}?view=all")).GetProperty("items").EnumerateArray()).GetProperty("id").GetInt64());
        await GetAsync(sara, $"{Desk}/{id}", HttpStatusCode.NotFound);
        await SendAsync(sara, $"{Desk}/{id}/messages", new { text = "Oi" }, expected: HttpStatusCode.NotFound);
        await GetAsync(sara, Support, HttpStatusCode.Forbidden);
        Assert.Equal("answered", (await SendAsync(sara, $"{Desk}/{asked}/messages", new { text = "Vou ver." })).GetProperty("status").GetString());
    }

    [DockerFact]
    public async Task ARequest_IsCheckedBeforeItIsKept()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        await scenario.PersonAsync("ana");
        var training = await scenario.TrainingAsync("SIPAT", days: 1);
        await scenario.LaunchAsync(training);
        using var ana = await SignInAsync(scenario.Factory, "ana");
        Assert.Equal("help.empty", await CodeAsync(ana, Mine, new { subject = "video", text = " ​ " }, HttpStatusCode.BadRequest));
        Assert.Equal("help.too_long", await CodeAsync(ana, Mine, new { subject = "video", text = string.Concat(Enumerable.Repeat("ab", 1001)) }, HttpStatusCode.BadRequest));

        // a subject nobody knows, or of the other side, is "another subject"; where the person was is said by its name
        Guid trackId;
        await using (var scope = scenario.Factory.Services.CreateAsyncScope())
            trackId = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().LearningTracks.Where(item => item.SipatEventId == training).Select(item => item.Id).SingleAsync();
        var first = await SendAsync(ana, Mine, new { subject = "plano", text = "Ajuda", page = $"/learning/tracks/{trackId}" });
        Assert.Equal("outro", first.GetProperty("subject").GetString());
        Assert.Equal("SIPAT › Dia 1", first.GetProperty("page").GetString());
        Assert.Equal("Meus certificados", (await SendAsync(ana, Mine, new { subject = "certificado", text = "Cadê?", page = "/learning/certificates" })).GetProperty("page").GetString());
        // an address made up says nothing
        Assert.Equal(JsonValueKind.Null, (await SendAsync(ana, Mine, new { subject = "certificado", text = "Não abre", page = "https://golpe.com/x" })).GetProperty("page").ValueKind);
        // the subject of something like "Outro assunto" never repeats a request: a second tap is the first one
        Assert.Equal(first.GetProperty("id").GetInt64(), (await SendAsync(ana, Mine, new { subject = "plano", text = "Ajuda" })).GetProperty("id").GetInt64());
        var id = first.GetProperty("id").GetInt64();
        await SendAsync(ana, $"{Mine}/{id}/messages", new { text = "Alguém?" });
        Assert.Equal(2, (await SendAsync(ana, $"{Mine}/{id}/messages", new { text = "Alguém?" })).GetProperty("messages").GetArrayLength());

        // five open at a time; one that ends makes room
        await SendAsync(ana, Mine, new { subject = "video", text = "Quarto" });
        await SendAsync(ana, Mine, new { subject = "video", text = "Quinto" });
        Assert.Equal("help.too_many", await CodeAsync(ana, Mine, new { subject = "video", text = "Sexto" }, HttpStatusCode.Conflict));
        await SendAsync(ana, $"{Mine}/{id}/close", new { });
        await SendAsync(ana, Mine, new { subject = "video", text = "Sexto" });

        // a conversation does not grow without end: past what anyone would write, the person opens another
        await using (var scope = scenario.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var long_ = await db.HelpRequests.Where(item => item.Status == HelpStatus.Waiting).OrderBy(item => item.Id).FirstAsync();
            db.HelpMessages.AddRange(Enumerable.Range(1, HelpLimits.MaximumMessages).Select(number => new HelpMessageEntity
            {
                RequestId = long_.Id,
                TenantId = long_.TenantId,
                AuthorId = long_.RequesterId,
                Body = $"Mensagem {number}",
                SentAt = DateTimeOffset.UtcNow.AddHours(-1)
            }));
            await db.SaveChangesAsync();
            Assert.Equal("help.too_many", await CodeAsync(ana, $"{Mine}/{long_.Id}/messages", new { text = "Mais uma" }, HttpStatusCode.Conflict));
            // who answers still can, to end it
            await scenario.Send(HttpMethod.Post, $"{Desk}/{long_.Id}/messages", new { text = "Resolvido" });
        }

        // who is silenced in the chat still asks for help
        Guid anaId;
        await using (var scope = scenario.Factory.Services.CreateAsyncScope())
            anaId = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Users.Where(user => user.EmployeeIdentifier == "ana").Select(user => user.Id).SingleAsync();
        await scenario.Send(HttpMethod.Put, $"/api/admin/comments/muted/{anaId}", new { muted = true }, HttpStatusCode.NoContent);
        Assert.Equal("waiting", (await SendAsync(ana, $"{Mine}/{id}/messages", new { text = "Preciso de ajuda" })).GetProperty("status").GetString());
    }
}
