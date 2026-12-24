using System.Diagnostics.CodeAnalysis;

namespace SipatOnline.Identity.Domain.Users;

/// <summary>
/// All the platform asks of a password, by whatever way it is chosen: how long it is, and nothing about what it is made of,
/// because whoever operates a machine gets it from someone else. Signing in asks nothing: a password from before the rule
/// goes on opening its account.
/// </summary>
public static class PasswordLength
{
    public const int Minimum = 6;
    public const int Maximum = 128;

    public static bool Fits([NotNullWhen(true)] string? password) => password is { Length: >= Minimum and <= Maximum };
}
