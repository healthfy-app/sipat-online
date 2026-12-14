namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>A file that goes with an e-mail: the name it is saved with, its type, as application/pdf, and what is in it.</summary>
public sealed record MailAttachment(string Name, string Type, ReadOnlyMemory<byte> Content);
