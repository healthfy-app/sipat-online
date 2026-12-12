using System.Globalization;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>The login of someone new whose line brings none: made from the name, with a number when it is taken.</summary>
public static class GeneratedLogin
{
    private const string Fallback = "participante";

    /// <summary>What the login of a name starts with: the name as a login, or a word that stands for anyone when the name gives none.</summary>
    public static string Stem(string name)
    {
        var candidate = ProfileText.LoginCandidate(name);
        return candidate.Length == 0 ? Fallback : candidate;
    }

    public static string For(string name, ISet<string> takenLogins)
    {
        var stem = Stem(name);
        var candidate = stem;
        for (var suffix = 2; takenLogins.Contains(Normalized(candidate)); suffix++)
            candidate = stem + suffix.ToString(CultureInfo.InvariantCulture);
        return candidate;
    }

    private static string Normalized(string login) =>
        LoginIdentifier.Create(login) is { IsSuccess: true } identifier ? identifier.Value.NormalizedValue : login.ToUpperInvariant();
}
