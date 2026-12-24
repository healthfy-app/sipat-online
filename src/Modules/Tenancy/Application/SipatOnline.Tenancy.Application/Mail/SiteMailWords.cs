namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>What the queue of the e-mails says of the ones that did not leave, and why one came when it says nothing of itself.</summary>
public static class SiteMailWords
{
    public const string Stale = "esperou demais: o que dizia não é mais novidade";

    public const string NothingToSay = "não tem mais o que dizer";

    public const string Unwritten = "não foi possível escrever o e-mail; o erro está no registro do servidor";

    /// <summary>The foot of an e-mail the site sent by itself, about something that was asked there.</summary>
    public const string Automatic = "E-mail automático da SIPAT Online, sobre um pedido ou um orçamento feito no site.";

    /// <summary>Over the address of the button, written out for a mail program that does not open it.</summary>
    public const string CopyAddress = "Se o botão não abrir, copie o endereço";

    /// <param name="answer">What the mail server said.</param>
    public static string Refused(string answer) => $"o servidor de e-mail não aceitou: {answer}";
}
