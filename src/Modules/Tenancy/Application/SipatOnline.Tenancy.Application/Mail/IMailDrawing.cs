namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>Draws an e-mail as the page whoever receives it sees.</summary>
public interface IMailDrawing
{
    string Draw(MailLetter letter);
}
