using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// An e-mail as a page, written for the mail programs as they are. It has no picture, so one that blocks pictures shows it
/// whole. The layout is in tables and every style is on its own element, because some drop the style sheet. Outlook gets
/// its own drawing of the button, and the address is also written out for whoever cannot click. It has one look, the light
/// one, and says so to the mail programs. Whatever a buyer typed is encoded before it is written.
/// </summary>
public sealed class MailPage(IOptions<SiteMailOptions> options) : IMailDrawing
{
    public string Render(string subject, MailContent content) =>
        MailPageHead.Of(subject, content.Preview) + MailPageHero.Of(content) + MailPageBody.Of(content) + MailPageFoot.Of(options.Value, content.Why);

    public string Draw(MailLetter letter) => Render(letter.Subject, letter.Content);
}
