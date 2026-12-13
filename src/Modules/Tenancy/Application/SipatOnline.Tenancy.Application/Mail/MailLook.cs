namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>The two looks an e-mail may have. The number is kept in the database.</summary>
public enum MailLook
{
    /// <summary>Light grey, with the green and the yellow only in the details: the look of every e-mail nobody chose one for.</summary>
    Gray = 0,

    /// <summary>The opening on dark green.</summary>
    Forest = 1,
}
