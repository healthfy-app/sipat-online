using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Platform;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.IntegrationTests.Engagement;

/// <summary>
/// The administration asks the operation for support, and the operation writes the frequent questions that each one
/// reads.
/// </summary>
public sealed class HelpSupportAndFaqApiTests : HelpScene
{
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
}
