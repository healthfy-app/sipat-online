namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>An e-mail ready to leave: who gets it, who an answer goes to, the subject and what it says.</summary>
public sealed record MailLetter(string To, string ReplyTo, string? ReplyToName, string Subject, MailContent Content)
{
    /// <summary>The file that goes with it, for the few that carry one.</summary>
    public MailAttachment? Attachment { get; init; }
}
