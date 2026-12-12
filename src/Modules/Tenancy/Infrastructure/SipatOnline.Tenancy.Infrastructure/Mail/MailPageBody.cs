using System.Text;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>The white card under the band: the numbered steps, the summary in two columns (one over the other on a phone) and the last lines.</summary>
internal static class MailPageBody
{
    public static string Of(MailContent content)
    {
        var html = new StringBuilder($$"""
            <tr><td class="pad" bgcolor="{{MailPalette.Surface}}" style="background-color:{{MailPalette.Surface}};border-radius:0 0 20px 20px;padding:36px 40px 40px;">

            """);
        if (content.Steps.Count > 0) html.Append(Steps(content));
        if (content.Facts.Count > 0) html.Append(Facts(content, content.Steps.Count == 0));
        var alone = content.Steps.Count == 0 && content.Facts.Count == 0;
        for (var index = 0; index < content.Closing.Count; index++) html.Append(Closing(content.Closing[index], alone && index == 0));
        return html.Append("</td></tr>\n").ToString();
    }

    private static string Heading(string? text, bool first) => text is null ? string.Empty : $$"""
        <h2 style="{{MailPalette.Type}}margin:{{(first ? "0 0 20px" : "14px 0 16px")}};font-size:20px;line-height:26px;font-weight:800;letter-spacing:-0.01em;color:{{MailPalette.Ink}};">{{MailMarkup.Text(text)}}</h2>

        """;

    private static string Steps(MailContent content)
    {
        var html = new StringBuilder(Heading(content.StepsTitle, true)).Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\">\n");
        for (var index = 0; index < content.Steps.Count; index++)
        {
            html.Append($$"""
                <tr>
                <td width="48" valign="top" style="width:48px;padding-bottom:18px;"><table role="presentation" cellpadding="0" cellspacing="0" border="0"><tr><td width="34" height="34" align="center" valign="middle" bgcolor="{{MailPalette.MintSoft}}" style="{{MailPalette.Type}}width:34px;height:34px;border-radius:17px;background-color:{{MailPalette.MintSoft}};font-size:15px;line-height:34px;font-weight:800;color:{{MailPalette.Brand}};">{{index + 1}}</td></tr></table></td>
                <td valign="top" style="padding-bottom:18px;">
                <p style="{{MailPalette.Type}}margin:0;font-size:16px;line-height:24px;font-weight:700;color:{{MailPalette.Ink}};">{{MailMarkup.Text(content.Steps[index].Title)}}</p>
                <p style="{{MailPalette.Type}}margin:2px 0 0;font-size:15px;line-height:23px;color:{{MailPalette.InkSoft}};">{{MailMarkup.Text(content.Steps[index].Text)}}</p>
                </td>
                </tr>

                """);
        }

        return html.Append("</table>\n").ToString();
    }

    private static string Facts(MailContent content, bool first)
    {
        var html = new StringBuilder(Heading(content.FactsTitle, first)).Append($$"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr><td bgcolor="{{MailPalette.Canvas}}" style="background-color:{{MailPalette.Canvas}};border-radius:14px;padding:6px 20px;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">

            """);
        for (var index = 0; index < content.Facts.Count; index++)
        {
            // a line between the rows, none above the first
            var line = index == 0 ? string.Empty : $"border-top:1px solid {MailPalette.Rule};";
            html.Append($$"""
                <tr>
                <td class="fact fact-label" width="34%" valign="top" style="{{MailPalette.Type}}padding:12px 12px 12px 0;{{line}}font-size:14px;line-height:22px;color:{{MailPalette.Muted}};">{{MailMarkup.Text(content.Facts[index].Label)}}</td>
                <td class="fact fact-value" valign="top" style="{{MailPalette.Type}}padding:12px 0;{{line}}font-size:15px;line-height:22px;font-weight:700;color:{{MailPalette.Ink}};word-break:break-word;">{{MailMarkup.Text(content.Facts[index].Value)}}</td>
                </tr>

                """);
        }

        return html.Append("</table>\n</td></tr></table>\n").ToString();
    }

    private static string Closing(string text, bool first) => $$"""
        <p style="{{MailPalette.Type}}margin:{{(first ? "0" : "24px 0 0")}};font-size:16px;line-height:26px;color:{{MailPalette.InkSoft}};">{{MailMarkup.Text(text)}}</p>

        """;
}
