using System.Globalization;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>The login of someone new whose line brings none: made from the name, with a number when it is taken.</summary>
public static class GeneratedLogin
{
    private const string Fallback = "participante";

    public static string For(string name, ISet<string> takenLogins)
    {
        var candidate = ProfileText.LoginCandidate(name);
        var stem = candidate.Length == 0 ? Fallback : candidate;
        candidate = stem;
        for (var suffix = 2; takenLogins.Contains(Normalized(candidate)); suffix++)
            candidate = stem + suffix.ToString(CultureInfo.InvariantCulture);
        return candidate;
    }

    private static string Normalized(string login) =>
        LoginIdentifier.Create(login) is { IsSuccess: true } identifier ? identifier.Value.NormalizedValue : login.ToUpperInvariant();
}
