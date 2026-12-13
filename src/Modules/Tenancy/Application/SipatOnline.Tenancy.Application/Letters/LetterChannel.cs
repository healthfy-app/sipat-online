namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>How the operation wrote to a company. The number is kept in the database.</summary>
public enum LetterChannel
{
    /// <summary>It left from the operation's own mail server, in the form of every e-mail of SIPAT Online.</summary>
    Email = 0,

    /// <summary>The operator opened WhatsApp with the text ready; whether it was sent there, only WhatsApp knows.</summary>
    Whatsapp = 1,
}
