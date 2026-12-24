using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Identity.Endpoints.Platform;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// A person asks the administration of their own company for help; the administration asks the operation for support;
/// and what they ask becomes the frequent questions. Each one reaches only their own side of it.
/// </summary>
public sealed class HelpApiTests
{
    private const string Mine = "/api/help/requests";
    private const string Desk = "/api/admin/help/requests";
    private const string Support = "/api/admin/help/support";
    private const string Operation = "/api/platform/help/requests";
    private const string Faq = "/api/platform/help/faq";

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
    public async Task TheAdministration_AsksTheOperationForSupport_AndTheAnswerComesToTheAdministration()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        await scenario.PersonAsync("ana");
        using var ana = await SignInAsync(factory, "ana");
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");
        var asked = (await SendAsync(ana, Mine, new { subject = "certificado", text = "Meu certificado saiu sem o nome" })).GetProperty("id").GetInt64();

        // from the person's request, the administration asks for support: another request, tied to that one
        var support = await scenario.Send(HttpMethod.Post, Support, new { subject = "certificado", text = "O certificado da Ana saiu sem nome.", originId = asked });
        var id = support.GetProperty("id").GetInt64();
        Assert.NotEqual(asked, id);
        Assert.Equal(asked, support.GetProperty("origin").GetProperty("id").GetInt64());
        Assert.Equal("ana", support.GetProperty("origin").GetProperty("requester").GetString());
        Assert.Equal("certificado", support.GetProperty("origin").GetProperty("subject").GetString());
        Assert.Equal(id, (await scenario.Get($"{Desk}/{asked}")).GetProperty("support").GetProperty("id").GetInt64());
        // the person's is still theirs to answer, and is not what the operation has to answer
        Assert.Equal(1, (await scenario.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
        Assert.Equal(1, (await GetAsync(operation, "/api/platform/help/attention")).GetProperty("waiting").GetInt32());

        // the person knows nothing of it
        Assert.Equal(asked, Assert.Single((await GetAsync(ana, "/api/help")).GetProperty("requests").EnumerateArray()).GetProperty("id").GetInt64());
        await GetAsync(ana, $"{Mine}/{id}", HttpStatusCode.NotFound);

        // the operation reads which company it is, and answers
        var waiting = Assert.Single((await GetAsync(operation, $"{Operation}?view=waiting")).GetProperty("items").EnumerateArray());
        Assert.Equal(id, waiting.GetProperty("id").GetInt64());
        Assert.Equal("Integration Test", waiting.GetProperty("company").GetString());
        Assert.Equal("Integration Administrator", waiting.GetProperty("requester").GetString());
        Assert.Equal("Meu certificado saiu sem o nome", (await GetAsync(operation, $"{Operation}/{id}")).GetProperty("origin").GetProperty("excerpt").GetString());
        Assert.Equal("answered", (await SendAsync(operation, $"{Operation}/{id}/messages", new { text = "Corrigido. Pode pedir para ela baixar de novo." })).GetProperty("status").GetString());
        Assert.Equal(0, (await GetAsync(operation, "/api/platform/help/attention")).GetProperty("waiting").GetInt32());

        // the answer is for the administration, whoever of it looks: never a name of the operation
        Assert.Equal(1, (await scenario.Get("/api/chat/state")).GetProperty("help").GetProperty("unread").GetInt32());
        await SendAsync(operation, "/api/platform/users",
            new CreatePlatformUserRequest(SipatOnlineApiFactory.DefaultTenantId, "rh", "Rita do RH", "SenhaInicial123", "ClientAdmin"), expected: HttpStatusCode.Created);
        using var rh = await SignInAsync(factory, "rh");
        var read = await GetAsync(rh, $"{Support}/{id}");
        var answer = read.GetProperty("messages").EnumerateArray().Last();
        Assert.Equal("operation", answer.GetProperty("side").GetString());
        Assert.Equal("Equipe SIPAT Online", answer.GetProperty("author").GetString());
        Assert.DoesNotContain("Platform Operator", read.GetRawText());
        await SendAsync(rh, $"{Support}/{id}/read", new { lastId = answer.GetProperty("id").GetInt64() }, expected: HttpStatusCode.NoContent);
        Assert.Equal(0, (await scenario.Get("/api/chat/state")).GetProperty("help").GetProperty("unread").GetInt32());
        Assert.Equal("waiting", (await SendAsync(rh, $"{Support}/{id}/messages", new { text = "Obrigada, vou avisar." })).GetProperty("status").GetString());
        Assert.Equal("Rita do RH", (await GetAsync(operation, $"{Operation}/{id}")).GetProperty("messages").EnumerateArray().Last().GetProperty("author").GetString());
        Assert.Equal("closed", (await SendAsync(operation, $"{Operation}/{id}/close", new { })).GetProperty("status").GetString());

        // the operation reads what the people of every company ask, and does not answer over their administration
        var people = Assert.Single((await GetAsync(operation, $"{Operation}?view=participants")).GetProperty("items").EnumerateArray());
        Assert.Equal(asked, people.GetProperty("id").GetInt64());
        Assert.False((await GetAsync(operation, $"{Operation}/{asked}")).GetProperty("canAnswer").GetBoolean());
        Assert.Equal("help.forbidden", await CodeAsync(operation, $"{Operation}/{asked}/messages", new { text = "Oi, Ana" }, HttpStatusCode.Forbidden));
        await SendAsync(operation, $"{Operation}/{asked}/close", new { }, expected: HttpStatusCode.Forbidden);

        // inside the company it does what the administration does, as the operation's team
        var inside = await SendAsync(operation, $"{Desk}/{asked}/messages", new { text = "Baixe de novo, por favor." });
        Assert.Equal("operation", inside.GetProperty("messages").EnumerateArray().Last().GetProperty("side").GetString());
        Assert.Equal("Equipe SIPAT Online", (await GetAsync(ana, $"{Mine}/{asked}")).GetProperty("messages").EnumerateArray().Last().GetProperty("author").GetString());
        // and it does not ask itself for support
        Assert.Equal("help.forbidden", await CodeAsync(operation, Support, new { subject = "outro", text = "Oi" }, HttpStatusCode.Forbidden));

        // a request of another company is not a reason to ask for support
        await SendAsync(operation, "/api/platform/companies",
            new CreateTenantRequest("outra-empresa", "Outra Empresa", "outra-admin", "Admin Outra", "AdminPassword123", "Bronze"), expected: HttpStatusCode.Created);
        using var other = await SignInAsync(factory, "outra-admin", "AdminPassword123", "outra-empresa.localhost");
        await SendAsync(other, Support, new { subject = "outro", text = "Oi", originId = asked }, expected: HttpStatusCode.NotFound);
        await GetAsync(other, $"{Support}/{id}", HttpStatusCode.NotFound);
        await SendAsync(other, Support, new { subject = "plano", text = "Como aumento o limite?" });

        // the operation filters by company and finds by what was said
        var theirs = await GetAsync(operation, $"{Operation}?view=waiting&companyId={SipatOnlineApiFactory.DefaultTenantId}");
        Assert.Empty(theirs.GetProperty("items").EnumerateArray());
        Assert.Single((await GetAsync(operation, $"{Operation}?view=waiting&q=LIMITE")).GetProperty("items").EnumerateArray());
        Assert.Empty((await GetAsync(operation, $"{Operation}?view=waiting&q=100%25")).GetProperty("items").EnumerateArray());
        Assert.Equal("Outra Empresa", Assert.Single((await GetAsync(operation, $"{Operation}?view=waiting&subject=plano")).GetProperty("items").EnumerateArray()).GetProperty("company").GetString());
    }

    [DockerFact]
    public async Task TheFrequentQuestions_AreWrittenByTheOperation_AndEachOneReadsTheirOwn()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var factory = scenario.Factory;
        await scenario.PersonAsync("ana");
        using var ana = await SignInAsync(factory, "ana");
        using var operation = await SignInAsync(factory, "platform-operator", "PlatformPassword123", "ops.localhost");
        var asked = (await SendAsync(ana, Mine, new { subject = "video", text = "O vídeo trava no 4G" })).GetProperty("id").GetInt64();
        Assert.Empty((await GetAsync(ana, "/api/help")).GetProperty("faq").EnumerateArray());

        var everyone = await SendAsync(operation, Faq, new { question = "O vídeo trava. E agora?", answer = "Espere carregar.\nOu use o wi-fi.", subject = "video", audience = "everyone", published = true, sourceRequestId = asked });
        var people = await SendAsync(operation, Faq, new { question = "Onde vejo meu certificado?", answer = "Em Meus certificados.", subject = "certificado", audience = "participants", published = true });
        var company = await SendAsync(operation, Faq, new { question = "Como importo a planilha?", answer = "Em Colaboradores.", subject = "pessoas", audience = "administration", published = true });
        await SendAsync(operation, Faq, new { question = "Rascunho", answer = "Ainda não.", subject = "video", audience = "everyone", published = false });

        Assert.Equal(["O vídeo trava. E agora?", "Onde vejo meu certificado?"], Questions(await GetAsync(ana, "/api/help")));
        Assert.Equal(["O vídeo trava. E agora?", "Como importo a planilha?"], Questions(await scenario.Get(Support)));
        // the request it came from says so, and the operation knows what is asked and has no question yet
        Assert.Equal(everyone.GetProperty("id").GetGuid(), (await GetAsync(operation, $"{Operation}/{asked}")).GetProperty("articleId").GetGuid());
        await SendAsync(ana, Mine, new { subject = "jogo", text = "Meus pontos sumiram" });
        var desk = await GetAsync(operation, Faq);
        Assert.Equal(4, desk.GetProperty("items").GetArrayLength());
        var demand = desk.GetProperty("demand").EnumerateArray().ToDictionary(item => item.GetProperty("subject").GetString()!, item => item);
        Assert.Equal(1, demand["video"].GetProperty("requests").GetInt32());
        Assert.Equal(1, demand["video"].GetProperty("articles").GetInt32());
        Assert.Equal(1, demand["jogo"].GetProperty("requests").GetInt32());
        Assert.Equal(0, demand["jogo"].GetProperty("articles").GetInt32());

        // corrected, put in another order, taken out
        var id = people.GetProperty("id").GetGuid();
        await SendAsync(operation, $"{Faq}/{id}", new { question = "Cadê meu certificado?", answer = "Em Meus certificados.", subject = "certificado", audience = "participants", published = true }, HttpMethod.Put);
        await SendAsync(operation, $"{Faq}/order", new { ids = new[] { id, everyone.GetProperty("id").GetGuid() } }, HttpMethod.Put, HttpStatusCode.NoContent);
        Assert.Equal(["Cadê meu certificado?", "O vídeo trava. E agora?"], Questions(await GetAsync(ana, "/api/help")));
        await SendAsync(operation, $"{Faq}/{everyone.GetProperty("id").GetGuid()}", new { }, HttpMethod.Delete, HttpStatusCode.NoContent);
        Assert.Equal(["Cadê meu certificado?"], Questions(await GetAsync(ana, "/api/help")));
        Assert.Equal(JsonValueKind.Null, (await GetAsync(operation, $"{Operation}/{asked}")).GetProperty("articleId").ValueKind);

        // what is refused
        Assert.Equal("help.faq.invalid", await CodeAsync(operation, Faq, new { question = " ", answer = "x", subject = "video", audience = "everyone", published = true }, HttpStatusCode.BadRequest));
        Assert.Equal("help.faq.invalid", await CodeAsync(operation, Faq, new { question = "Oi?", answer = string.Concat(Enumerable.Repeat("ab", 2001)), subject = "video", audience = "everyone", published = true }, HttpStatusCode.BadRequest));
        await SendAsync(operation, $"{Faq}/{Guid.NewGuid()}", new { question = "Oi?", answer = "x", subject = "video", audience = "everyone", published = true }, HttpMethod.Put, HttpStatusCode.NotFound);
        await SendAsync(scenario.Admin, Faq, new { question = "Oi?", answer = "x", subject = "video", audience = "everyone", published = true }, expected: HttpStatusCode.NotFound);

        static string[] Questions(JsonElement page) => page.GetProperty("faq").EnumerateArray().Select(item => item.GetProperty("question").GetString()!).ToArray();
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

    private static async Task<HttpClient> SignInAsync(SipatOnlineApiFactory factory, string login, string password = "SenhaInicial123", string host = "integration-test.localhost")
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri($"https://{host}"), AllowAutoRedirect = false });
        await SendAsync(client, host == "ops.localhost" ? "/api/platform/identity/login" : "/api/identity/login",
            new LoginRequest(login, password), expected: HttpStatusCode.NoContent);
        return client;
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string path, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var request = Message(client, HttpMethod.Get, path);
        using var response = await client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    private static async Task<JsonElement> SendAsync(HttpClient client, string path, object body, HttpMethod? method = null, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = Message(client, method ?? HttpMethod.Post, path);
        request.Content = JsonContent.Create(body);
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    /// <summary>The operation calls a company's routes saying which company it is in.</summary>
    private static HttpRequestMessage Message(HttpClient client, HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        if (client.BaseAddress!.Host == "ops.localhost" && path.StartsWith("/api/admin/", StringComparison.Ordinal))
            request.Headers.Add("X-Sipat-Company", SipatOnlineApiFactory.DefaultTenantId.ToString("D"));
        return request;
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
