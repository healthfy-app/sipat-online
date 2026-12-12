namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// The password a person chooses for themselves: what the platform asks of any password (its length, and nothing about
/// what it is made of), except that it is not the login itself, which is printed on the badge and colleagues know.
/// </summary>
public static class SignupPassword
{
    public const int MinimumLength = 6;
    public const int MaximumLength = 128;

    /// <summary>Why the password cannot be used, or null when it can.</summary>
    public static string? Refusal(string? password, string login)
    {
        if (password is null || password.Length < MinimumLength) return $"A senha precisa de pelo menos {MinimumLength} caracteres.";
        if (password.Length > MaximumLength) return $"A senha pode ter até {MaximumLength} caracteres.";
        return string.Equals(password.Trim(), login, StringComparison.OrdinalIgnoreCase) ? "A senha não pode ser igual ao login." : null;
    }
}
