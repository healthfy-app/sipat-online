using System.Text;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>An e-mail as plain text, for the mail programs that show no page: the same words, in the same order.</summary>
public sealed class MailPlainText(IOptions<SiteMailOptions> options)
{
    public string Render(MailContent content)
    {
        var text = new StringBuilder().AppendLine($"{content.Title} {content.TitleAccent}").AppendLine();
        foreach (var line in content.Opening) text.AppendLine(line).AppendLine();
        if (content.Action is { } action)
        {
            text.AppendLine($"{action.Label}: {action.Address}").AppendLine();
            if (action.Note is not null) text.AppendLine(action.Note).AppendLine();
        }

        if (content.Steps.Count > 0)
        {
            if (content.StepsTitle is not null) text.AppendLine(content.StepsTitle);
            for (var index = 0; index < content.Steps.Count; index++)
                text.AppendLine($"{index + 1}. {content.Steps[index].Title}: {content.Steps[index].Text}");
            text.AppendLine();
        }

        if (content.Facts.Count > 0)
        {
            if (content.FactsTitle is not null) text.AppendLine(content.FactsTitle);
            foreach (var fact in content.Facts) text.AppendLine($"{fact.Label}: {fact.Value}");
            text.AppendLine();
        }

        foreach (var line in content.Closing) text.AppendLine(line).AppendLine();
        text.AppendLine("--").AppendLine($"SIPAT Online · WhatsApp {options.Value.WhatsappNumber}").AppendLine(options.Value.LegalLine);
        if (content.Why is not null) text.AppendLine(content.Why);
        return text.ToString();
    }
}
