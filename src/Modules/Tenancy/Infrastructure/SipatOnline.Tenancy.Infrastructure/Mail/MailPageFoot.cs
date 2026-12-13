namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>The foot of the page: how to reach SIPAT Online, who is behind it and why the e-mail came.</summary>
internal static class MailPageFoot
{
    private const string Automatic = "E-mail automático da SIPAT Online, sobre um pedido ou um orçamento feito no site.";

    public static string Of(SiteMailOptions options, string? why) => $$"""
        <tr><td class="pad" style="padding:24px 40px 0;">
        <p style="{{MailPalette.Type}}margin:0;font-size:13px;line-height:21px;color:{{MailPalette.Muted}};">SIPAT Online · WhatsApp <a href="{{MailMarkup.Text(options.Whatsapp)}}" target="_blank" style="color:{{MailPalette.Brand}};text-decoration:underline;">{{MailMarkup.Text(options.WhatsappNumber)}}</a></p>
        <p style="{{MailPalette.Type}}margin:2px 0 0;font-size:13px;line-height:21px;color:{{MailPalette.Muted}};">{{MailMarkup.Text(options.LegalLine)}}</p>
        <p style="{{MailPalette.Type}}margin:12px 0 0;font-size:13px;line-height:21px;color:{{MailPalette.Muted}};">{{MailMarkup.Text(why ?? Automatic)}}</p>
        </td></tr>
        </table>
        <!--[if mso]></td></tr></table><![endif]-->
        </td></tr></table>
        </body>
        </html>

        """;
}
