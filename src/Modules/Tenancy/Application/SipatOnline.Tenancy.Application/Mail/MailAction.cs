namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>The button of an e-mail: what it says, where it goes and the line under it.</summary>
public sealed record MailAction(string Label, string Address, string? Note = null);
