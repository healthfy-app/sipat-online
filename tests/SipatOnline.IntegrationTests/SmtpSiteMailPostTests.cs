using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Quotes;

namespace SipatOnline.IntegrationTests;

/// <summary>How the platform introduces itself to the mail server. Needs no database, and the server is one of this test.</summary>
public sealed class SmtpSiteMailPostTests
{
    private const string PlatformHost = "ops.sipat.test";

    /// <summary>In a container the machine's name is a code without a domain, and the mail server refuses every e-mail for it.</summary>
    [Fact]
    public async Task It_says_the_address_of_the_platform_and_never_the_name_of_the_machine()
    {
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var greeting = GreetingAsync(server);
        var site = Options.Create(new SiteMailOptions());
        var post = new SmtpSiteMailPost(
            Options.Create(new QuoteMailOptions { Host = "127.0.0.1", Port = ((IPEndPoint)server.LocalEndpoint).Port, User = "contato@sipat.test", To = "contato@sipat.test" }),
            Options.Create(new TenantRuntimeOptions { PlatformHost = PlatformHost }),
            new MailEnvelope(new MailPage(site), new MailPlainText(site)));
        var letter = new MailLetter("ana@boasafra.test", "contato@sipat.test", null, "Orçamento", new MailContent("a", "b", "c", "d", ["e"]));

        // this server has no TLS, and the password never travels without it
        await Assert.ThrowsAsync<MailPostException>(() => post.SendAsync(Guid.NewGuid(), letter, CancellationToken.None));

        Assert.Equal($"EHLO {PlatformHost}", await greeting);
    }

    private static async Task<string?> GreetingAsync(TcpListener server)
    {
        using var client = await server.AcceptTcpClientAsync();
        using var reader = new StreamReader(client.GetStream(), Encoding.ASCII);
        await using var writer = new StreamWriter(client.GetStream(), Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
        await writer.WriteLineAsync("220 mail.sipat.test");
        var greeting = await reader.ReadLineAsync();
        await writer.WriteLineAsync("250 mail.sipat.test");
        await reader.ReadLineAsync();
        return greeting;
    }
}
