using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// "Esqueci minha senha" at the login page of Aurora: who has an e-mail gets a link that opens once; who has none becomes
/// a request of help to the administration; and the answer never tells whether a login exists.
/// </summary>
public sealed class PasswordRecoveryTests
{
    private const string Password = "SenhaInicial123";
    private const string NewPassword = "OutraSenha456";
    private const string Forgot = "/api/identity/password/forgot";
    private const string New = "/api/identity/password/new";

    [DockerFact]
    public async Task The_link_of_the_e_mail_gives_a_new_password_once()
    {
        await using var host = await TrainingAudienceScenario.StartAsync();
        await using var aurora = await host.OtherCompanyAsync("aurora", "Empresa Aurora");
        var ana = await aurora.PersonAsync("aurora-ana");
        await aurora.Send(HttpMethod.Put, $"/api/admin/users/{ana:D}/profile", new { email = "ana@aurora.example" });
        using var visitor = Client(host);

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(visitor, Forgot, new { loginIdentifier = "aurora-ana" })).Status);
        // asked again at once, it is still one e-mail waiting
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(visitor, Forgot, new { loginIdentifier = "aurora-ana" })).Status);
        Assert.Equal(1, await MailsAsync(host, ana));

        var (letter, key) = await LetterAsync(host, ana);
        Assert.Equal("ana@aurora.example", letter.To);
        Assert.Contains("Empresa Aurora", letter.Subject, StringComparison.Ordinal);
        Assert.StartsWith("https://aurora.", letter.Content.Action!.Address, StringComparison.Ordinal);
        Assert.Contains("/nova-senha#u=", letter.Content.Action.Address, StringComparison.Ordinal);
        Assert.Contains("30 minutos", letter.Content.Action.Note, StringComparison.Ordinal);

        // a weak password leaves the key good; a wrong key and another account's key open nothing
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(visitor, New, new { userId = ana, key, newPassword = "123" })).Status);
        var wrong = await SendAsync(visitor, New, new { userId = ana, key = key + "x", newPassword = NewPassword });
        Assert.Equal("identity.password.link_spent", wrong.Json.GetProperty("code").GetString());
        var bruno = await aurora.PersonAsync("aurora-bruno");
        Assert.Equal("identity.password.link_spent", (await SendAsync(visitor, New, new { userId = bruno, key, newPassword = NewPassword })).Json.GetProperty("code").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(visitor, New, new { userId = ana, key, newPassword = NewPassword })).Status);

        // the new password opens, the old one does not, and the key is spent
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(Client(host), "/api/identity/login", new LoginRequest("aurora-ana", Password))).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(Client(host), "/api/identity/login", new LoginRequest("aurora-ana", NewPassword))).Status);
        Assert.Equal("identity.password.link_spent", (await SendAsync(visitor, New, new { userId = ana, key, newPassword = "MaisUmaSenha789" })).Json.GetProperty("code").GetString());
    }

    [DockerFact]
    public async Task A_login_that_is_an_e_mail_gets_the_link_there()
    {
        await using var host = await TrainingAudienceScenario.StartAsync();
        await using var aurora = await host.OtherCompanyAsync("aurora", "Empresa Aurora");
        var gestora = await aurora.PersonAsync("gestora@aurora.example");
        using var visitor = Client(host);

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(visitor, Forgot, new { loginIdentifier = "gestora@aurora.example" })).Status);

        Assert.Equal(1, await MailsAsync(host, gestora));
        Assert.Equal("gestora@aurora.example", (await LetterAsync(host, gestora)).Letter.To, ignoreCase: true);
        Assert.Equal(0, (await aurora.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
    }

    [DockerFact]
    public async Task Without_e_mail_the_administration_hears_of_it_and_an_unknown_login_hears_the_same()
    {
        await using var host = await TrainingAudienceScenario.StartAsync();
        await using var aurora = await host.OtherCompanyAsync("aurora", "Empresa Aurora");
        var ana = await aurora.PersonAsync("aurora-ana");
        using var visitor = Client(host);

        Assert.Equal(0, (await aurora.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
        var known = await SendAsync(visitor, Forgot, new { loginIdentifier = "aurora-ana" });
        var unknown = await SendAsync(visitor, Forgot, new { loginIdentifier = "aurora-ninguem" });

        Assert.Equal(HttpStatusCode.NoContent, known.Status);
        Assert.Equal(HttpStatusCode.NoContent, unknown.Status);
        Assert.Equal(0, await MailsAsync(host, ana));
        // one request of help in Ana's name waits at the administration; asked again, it is the same one
        Assert.Equal(1, (await aurora.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
        await SendAsync(visitor, Forgot, new { loginIdentifier = "aurora-ana" });
        Assert.Equal(1, (await aurora.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
        // hours later too, while nobody answers it
        using (var scope = host.Factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().HelpRequests.IgnoreQueryFilters()
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.OpenedAt, item => item.OpenedAt.AddHours(-5)));
        await SendAsync(visitor, Forgot, new { loginIdentifier = "aurora-ana" });
        Assert.Equal(1, (await aurora.Get("/api/chat/state")).GetProperty("help").GetProperty("waiting").GetInt32());
        // and the password is the same
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(Client(host), "/api/identity/login", new LoginRequest("aurora-ana", Password))).Status);
    }

    private static HttpClient Client(TrainingAudienceScenario host) =>
        host.Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://aurora.localhost"), AllowAutoRedirect = false });

    /// <summary>How many e-mails of a forgotten password are in the queue for this account.</summary>
    private static async Task<int> MailsAsync(TrainingAudienceScenario host, Guid user)
    {
        using var scope = host.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        return await db.SiteMails.CountAsync(mail => mail.Kind == (int)SiteMailKind.PasswordReset && mail.Reference == user);
    }

    /// <summary>The e-mail as the queue would write it now, and the key its link carries.</summary>
    private static async Task<(MailLetter Letter, string Key)> LetterAsync(TrainingAudienceScenario host, Guid user)
    {
        using var scope = host.Factory.Services.CreateScope();
        var writer = scope.ServiceProvider.GetServices<ISiteMailWriter>().Single(item => item.Kind == SiteMailKind.PasswordReset);
        var letter = (await writer.WriteAsync(user, CancellationToken.None))!;
        var fragment = letter.Content.Action!.Address.Split('#')[1];
        var key = fragment.Split('&').Single(part => part.StartsWith("k=", StringComparison.Ordinal))[2..];
        return (letter, Uri.UnescapeDataString(key));
    }

    /// <summary>A write as the page sends it, with the antiforgery token, and whatever it answers.</summary>
    private static async Task<(HttpStatusCode Status, JsonElement Json)> SendAsync(HttpClient client, string path, object body)
    {
        var token = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery"))!.RequestToken;
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", token);
        using var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        if (text.Length == 0 || response.Content.Headers.ContentType?.MediaType?.Contains("json") != true) return (response.StatusCode, default);
        using var json = JsonDocument.Parse(text);
        return (response.StatusCode, json.RootElement.Clone());
    }
}
