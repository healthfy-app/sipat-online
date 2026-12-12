namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>What one round of the queue did: how many e-mails left, and how many failed and wait for another try.</summary>
public sealed record SiteMailRound(int Sent, int Failed);
