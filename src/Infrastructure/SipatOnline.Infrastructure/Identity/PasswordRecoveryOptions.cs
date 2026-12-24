namespace SipatOnline.Infrastructure.Identity;

/// <summary>The times of "Esqueci minha senha": how long the link of the e-mail lasts, and how soon the e-mail may leave again.</summary>
public sealed class PasswordRecoveryOptions
{
    public const string SectionName = "SipatOnline:PasswordRecovery";

    /// <summary>
    /// How long the link lasts, from the moment the e-mail leaves. It is the lifetime of ASP.NET Identity's tokens; the
    /// e-mail says it in minutes, and the page that asks says the same (recoveryLinkMinutes).
    /// </summary>
    public TimeSpan LinkLifetime { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>Asked again within this time of the last ask, no second e-mail leaves: the link of the first is still good.</summary>
    public TimeSpan MailRest { get; set; } = TimeSpan.FromMinutes(2);

    public bool IsValid => LinkLifetime > TimeSpan.Zero && MailRest >= TimeSpan.Zero;
}
