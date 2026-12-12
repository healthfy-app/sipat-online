namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>An e-mail ready to leave: who gets it, who an answer goes to, the subject and what it says.</summary>
public sealed record MailLetter(string To, string ReplyTo, string? ReplyToName, string Subject, MailContent Content);
