using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Microsoft.Extensions.Options;
using MimeKit;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Infrastructure.Mail;

namespace SipatOnline.IntegrationTests.Tenancy.Mail;

/// <summary>What leaves for the mail server when a visitor typed something hostile. Needs no database and no network.</summary>
public sealed class SiteMailEnvelopeTests
{
    private const string Hostile = "Boa\r\nBcc: x@y.com <script>alert(1)</script>";

    [Fact]
    public void What_a_visitor_typed_stays_text_in_the_headers_and_in_the_page()
    {
        var options = Options.Create(new SiteMailOptions());
        var envelope = new MailEnvelope(new MailPage(options), new MailPlainText(options));
        var id = Guid.NewGuid();
        var letter = new MailLetter("a@sipat.test,b@sipat.test", "ana@boasafra.test", Hostile, $"Orçamento de {Hostile}",
            new MailContent(Hostile, "Orçamento", Hostile, "chegou", [Hostile]) { Facts = [new MailFact("Empresa", Hostile)] })
        {
            Attachment = new MailAttachment("Orcamento.pdf", MediaTypeNames.Application.Pdf, "%PDF"u8.ToArray()),
        };

        using var message = envelope.Seal(id, new MailAddress("contato@sipat.test"), letter);

        Assert.DoesNotContain(message.Subject, char.IsControl);
        Assert.Equal(2, message.To.Count);
        Assert.Equal($"<{id:N}@sipat.test>", message.Headers["Message-ID"]);
        Assert.Equal([MediaTypeNames.Text.Plain, MediaTypeNames.Text.Html], message.AlternateViews.Select(view => view.ContentType.MediaType));
        // as it goes to the mail server
        using var posted = MimeMessage.CreateFromMailMessage(message);
        Assert.Equal($"{id:N}@sipat.test", posted.MessageId);
        Assert.Equal("auto-generated", posted.Headers[HeaderId.AutoSubmitted]);
        Assert.Null(posted.Headers[HeaderId.Bcc]);
        Assert.Equal(message.Subject, posted.Subject);
        Assert.Contains("&lt;script&gt;", posted.HtmlBody, StringComparison.Ordinal);
        Assert.NotNull(posted.TextBody);
        var file = Assert.IsType<MimePart>(Assert.Single(posted.Attachments));
        Assert.Equal(("Orcamento.pdf", MediaTypeNames.Application.Pdf), (file.FileName, file.ContentType.MimeType));
        using var reader = new StreamReader(message.AlternateViews[1].ContentStream, Encoding.UTF8);
        var page = reader.ReadToEnd();
        Assert.Contains("&lt;script&gt;", page, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", page, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Enviado porque alguém pediu uma senha nova.")]
    public void The_page_and_the_plain_text_give_the_same_reason_for_the_e_mail(string? why)
    {
        var options = Options.Create(new SiteMailOptions());
        var content = new MailContent("", "", "", "", []);
        if (why is not null) content = content with { Why = why };

        var said = why ?? SiteMailWords.Automatic;
        Assert.Contains(said, WebUtility.HtmlDecode(new MailPage(options).Render("Senha nova", content)), StringComparison.Ordinal);
        Assert.Contains(said, new MailPlainText(options).Render(content), StringComparison.Ordinal);
    }
}
