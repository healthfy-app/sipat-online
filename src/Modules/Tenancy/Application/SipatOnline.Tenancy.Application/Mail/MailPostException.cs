namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>The mail server did not answer, or refused the e-mail.</summary>
public sealed class MailPostException : Exception
{
    public MailPostException()
    {
    }

    public MailPostException(string message)
        : base(message)
    {
    }

    public MailPostException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
