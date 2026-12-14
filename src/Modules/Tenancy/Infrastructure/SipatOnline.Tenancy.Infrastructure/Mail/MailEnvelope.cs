using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// An e-mail as the mail server takes it, in two forms: the plain text first and the page after it, so each mail program
/// shows the richest one it can. The id of the e-mail is its Message-ID: the same e-mail handed over twice is one message
/// to whoever receives it.
/// </summary>
public sealed class MailEnvelope(MailPage page, MailPlainText plain)
{
    public MailMessage Seal(Guid id, MailAddress from, MailLetter letter)
    {
        var message = new MailMessage { From = from, Subject = OneLine(letter.Subject), SubjectEncoding = Encoding.UTF8, HeadersEncoding = Encoding.UTF8 };
        message.To.Add(letter.To);
        message.ReplyToList.Add(letter.ReplyToName is null ? new MailAddress(letter.ReplyTo) : new MailAddress(letter.ReplyTo, OneLine(letter.ReplyToName)));
        message.Headers.Add("Message-ID", $"<{id:N}@{from.Host}>");
        // nobody's "out of office" answers an e-mail a machine wrote
        message.Headers.Add("Auto-Submitted", "auto-generated");
        message.Headers.Add("X-Auto-Response-Suppress", "All");
        message.AlternateViews.Add(View(plain.Render(letter.Content), MediaTypeNames.Text.Plain));
        message.AlternateViews.Add(View(page.Render(letter.Subject, letter.Content), MediaTypeNames.Text.Html));
        if (letter.Attachment is { } file)
            message.Attachments.Add(new Attachment(new MemoryStream(file.Content.ToArray()), OneLine(file.Name), file.Type));
        return message;
    }

    /// <summary>A header is one line: what a visitor typed with a line break would make the whole e-mail impossible to send.</summary>
    private static string OneLine(string text) => string.Concat(text.Select(character => char.IsControl(character) ? ' ' : character));

    /// <summary>In base64, so no line of the page is longer than a mail server takes.</summary>
    private static AlternateView View(string text, string type)
    {
        var view = AlternateView.CreateAlternateViewFromString(text, Encoding.UTF8, type);
        view.TransferEncoding = TransferEncoding.Base64;
        return view;
    }
}
