namespace SipatOnline.Identity.Contracts;

/// <summary>The passwords of the accounts, for who asks for one outside the sign-in.</summary>
public interface IAccountPasswords
{
    /// <summary>Whether an account may have it, so that whoever typed it hears so before anything is made.</summary>
    Task<bool> AcceptsAsync(string? password);

    /// <summary>
    /// Lets the account choose a new password, once and for a while. Null when it is gone, stopped, of no company or has
    /// nowhere to send the link to.
    /// </summary>
    Task<PasswordReset?> StartResetAsync(Guid accountId);
}
