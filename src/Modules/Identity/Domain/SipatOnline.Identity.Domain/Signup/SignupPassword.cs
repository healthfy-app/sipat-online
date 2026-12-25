using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Domain.Signup;

/// <summary>
/// The password a person chooses for themselves: what the platform asks of any password (<see cref="PasswordLength"/>), and
/// that it is not the login itself, which is printed on the badge and colleagues know.
/// </summary>
public static class SignupPassword
{
    /// <summary>Why the password cannot be used, or null when it can.</summary>
    public static DomainError? Refusal(string? password, string login)
    {
        if (!PasswordLength.Fits(password)) return password?.Length > PasswordLength.Maximum ? SignupPasswordErrors.TooLong : SignupPasswordErrors.TooShort;
        return string.Equals(password.Trim(), login, StringComparison.OrdinalIgnoreCase) ? SignupPasswordErrors.IsTheLogin : null;
    }
}
