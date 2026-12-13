using System.Text;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// The band that opens the e-mail, grey unless it was asked in dark green: the name of SIPAT Online in letters (a logo would be a picture, and pictures get
/// blocked), what the e-mail is about, and the one thing to do. The button is drawn a second time for Outlook, which
/// ignores the first; and under it the address is written out, for whoever cannot click.
/// </summary>
internal static class MailPageHero
{
    public static string Of(MailContent content)
    {
        var tone = MailHeroTone.Of(content.Look);
        // the green and yellow line the platform has at its own top
        var html = new StringBuilder($$"""
            <tr><td style="padding:0;"><table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr>
            <td width="78%" height="6" bgcolor="{{MailPalette.Brand}}" style="height:6px;border-radius:14px 0 0 0;background-color:{{MailPalette.Brand}};font-size:0;line-height:6px;">&nbsp;</td>
            <td width="22%" height="6" bgcolor="{{MailPalette.Signal}}" style="height:6px;border-radius:0 14px 0 0;background-color:{{MailPalette.Signal}};font-size:0;line-height:6px;">&nbsp;</td>
            </tr></table></td></tr>
            <tr><td class="pad" bgcolor="{{tone.Band}}" style="background-color:{{tone.Band}};padding:28px 40px 36px;">
            <p style="{{MailPalette.Type}}margin:0;font-size:19px;line-height:24px;font-weight:800;letter-spacing:-0.02em;color:{{tone.Name}};">SIPAT Online</p>
            <p style="{{MailPalette.Type}}margin:36px 0 0;font-size:12px;line-height:18px;font-weight:700;letter-spacing:0.14em;text-transform:uppercase;color:{{tone.Eyebrow}};">{{MailMarkup.Text(content.Eyebrow)}}</p>
            <h1 class="title" style="{{MailPalette.Type}}margin:10px 0 0;font-size:32px;line-height:38px;font-weight:800;letter-spacing:-0.02em;color:{{tone.Title}};">{{MailMarkup.Text(content.Title)}} <span style="color:{{tone.Accent}};">{{MailMarkup.Text(content.TitleAccent)}}</span></h1>

            """);
        for (var index = 0; index < content.Opening.Count; index++) html.Append(Paragraph(content.Opening[index], index == 0, tone));
        if (content.Action is { } action) html.Append(Button(action, tone));
        return html.Append("</td></tr>\n").ToString();
    }

    /// <summary>The first line greets, or says the news, and stands out; the others explain.</summary>
    private static string Paragraph(string text, bool first, MailHeroTone tone) => first
        ? $$"""
            <p style="{{MailPalette.Type}}margin:20px 0 0;font-size:17px;line-height:26px;font-weight:600;color:{{tone.Title}};">{{MailMarkup.Text(text)}}</p>

            """
        : $$"""
            <p style="{{MailPalette.Type}}margin:8px 0 0;font-size:16px;line-height:26px;color:{{tone.Text}};">{{MailMarkup.Text(text)}}</p>

            """;

    private static string Button(MailAction action, MailHeroTone tone)
    {
        var address = MailMarkup.Text(action.Address);
        var label = MailMarkup.Text(action.Label);
        var html = $$"""
            <table role="presentation" cellpadding="0" cellspacing="0" border="0"><tr><td style="padding-top:28px;">
            <!--[if mso]>
            <v:roundrect xmlns:v="urn:schemas-microsoft-com:vml" xmlns:w="urn:schemas-microsoft-com:office:word" href="{{address}}" style="height:54px;v-text-anchor:middle;width:290px;" arcsize="19%" stroke="f" fillcolor="{{tone.Button}}">
            <w:anchorlock/>
            <center style="color:{{tone.ButtonText}};font-family:'Segoe UI',Arial,sans-serif;font-size:17px;font-weight:bold;">{{label}}</center>
            </v:roundrect>
            <![endif]-->
            <!--[if !mso]><!-->
            <a href="{{address}}" target="_blank" style="{{MailPalette.Type}}display:inline-block;background-color:{{tone.Button}};border-radius:10px;padding:17px 34px;font-size:17px;line-height:20px;font-weight:800;color:{{tone.ButtonText}};text-decoration:none;">{{label}}</a>
            <!--<![endif]-->
            </td></tr></table>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr><td style="padding-top:20px;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr><td bgcolor="{{tone.Box}}" style="background-color:{{tone.Box}};border:1px solid {{tone.BoxLine}};border-radius:10px;padding:14px 18px;">
            <p style="{{MailPalette.Type}}margin:0;font-size:12px;line-height:18px;font-weight:700;letter-spacing:0.08em;text-transform:uppercase;color:{{tone.Muted}};">Se o botão não abrir, copie o endereço</p>
            <p style="{{MailPalette.Type}}margin:4px 0 0;font-size:16px;line-height:24px;font-weight:700;word-break:break-all;"><a href="{{address}}" target="_blank" style="color:{{tone.Link}};text-decoration:none;">{{address}}</a></p>
            </td></tr></table>
            </td></tr></table>

            """;
        return action.Note is null ? html : html + $$"""
            <p style="{{MailPalette.Type}}margin:16px 0 0;font-size:14px;line-height:22px;color:{{tone.Muted}};">{{MailMarkup.Text(action.Note)}}</p>

            """;
    }
}
