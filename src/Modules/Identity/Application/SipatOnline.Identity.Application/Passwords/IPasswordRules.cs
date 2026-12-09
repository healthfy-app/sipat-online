namespace SipatOnline.Identity.Application.Passwords;

/// <summary>The rules of the platform's passwords: which it accepts, and how one is kept.</summary>
public interface IPasswordRules
{
    /// <summary>Whether the creation of an account would take it, so a preview refuses what the save would refuse.</summary>
    Task<bool> AcceptsAsync(string password);

    /// <summary>How each password is kept, in the same order. All at once: one by one, a sheet of hundreds outlasts the request.</summary>
    IReadOnlyList<string> Hash(IReadOnlyList<string> passwords);

    /// <summary>Whether each password is not the one kept; with none kept, it is not. All at once, for the same reason.</summary>
    IReadOnlyList<bool> Differ(IReadOnlyList<PasswordCheck> checks);
}
