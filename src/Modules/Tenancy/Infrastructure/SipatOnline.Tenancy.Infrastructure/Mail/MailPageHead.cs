namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// The top of the page: what tells the mail programs how to treat it, the few styles that only a style sheet can carry
/// (the phone; everything else is on each element) and the line the inbox shows beside the subject. The page says it has
/// one look, the light one: a client never gets a dark version of it, where the mail program leaves that to the sender.
/// </summary>
internal static class MailPageHead
{
    /// <summary>After the preview, so the inbox does not fill the rest of its line with the start of the page.</summary>
    private static readonly string Filler = string.Concat(Enumerable.Repeat("&#847;&zwnj;&nbsp;", 60));

    public static string Of(string subject, string preview) => $$"""
        <!DOCTYPE html>
        <html lang="pt-BR" dir="ltr" xmlns:v="urn:schemas-microsoft-com:vml" xmlns:o="urn:schemas-microsoft-com:office:office">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <meta name="x-apple-disable-message-reformatting">
        <meta name="format-detection" content="telephone=no, date=no, address=no, email=no, url=no">
        <meta name="color-scheme" content="light only">
        <meta name="supported-color-schemes" content="light only">
        <title>{{MailMarkup.Text(subject)}}</title>
        <!--[if mso]>
        <noscript><xml><o:OfficeDocumentSettings><o:PixelsPerInch>96</o:PixelsPerInch></o:OfficeDocumentSettings></xml></noscript>
        <style>table, td, h1, h2, p, a, span { font-family: 'Segoe UI', Arial, sans-serif !important; }</style>
        <![endif]-->
        <style>
        :root { color-scheme: light only; supported-color-schemes: light only; }
        html, body { margin: 0 !important; padding: 0 !important; width: 100% !important; }
        body { -webkit-text-size-adjust: 100%; -ms-text-size-adjust: 100%; }
        table { mso-table-lspace: 0pt; mso-table-rspace: 0pt; }
        a[x-apple-data-detectors] { color: inherit !important; text-decoration: none !important; font: inherit !important; }
        @media only screen and (max-width: 620px) {
          .pad { padding-left: 24px !important; padding-right: 24px !important; }
          .title { font-size: 27px !important; line-height: 33px !important; }
          .fact { display: block !important; width: auto !important; }
          .fact-label { padding-bottom: 0 !important; }
          .fact-value { border-top: 0 !important; padding-top: 0 !important; }
        }
        </style>
        </head>
        <body style="margin:0;padding:0;width:100%;background-color:{{MailPalette.Canvas}};">
        <div style="display:none;max-height:0;max-width:0;overflow:hidden;opacity:0;mso-hide:all;font-size:1px;line-height:1px;color:{{MailPalette.Canvas}};">{{MailMarkup.Text(preview)}}{{Filler}}</div>
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" bgcolor="{{MailPalette.Canvas}}" style="background-color:{{MailPalette.Canvas}};">
        <tr><td align="center" style="padding:24px 12px 40px;">
        <!--[if mso]><table role="presentation" width="600" align="center" cellpadding="0" cellspacing="0" border="0"><tr><td><![endif]-->
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="width:100%;max-width:600px;">

        """;
}
