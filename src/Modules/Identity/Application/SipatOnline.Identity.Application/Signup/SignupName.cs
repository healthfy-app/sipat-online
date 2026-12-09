using System.Globalization;
using System.Text;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The name a person types for themselves: it goes on the certificate and is what the company recognizes them by.</summary>
public static class SignupName
{
    public const int MaximumLength = DisplayName.MaximumLength;
    private static readonly HashSet<string> Particles = ["DA", "DE", "DO", "DAS", "DOS", "E"];

    /// <summary>The name tidied, or null when it is not a person's full name (one word, numbers, symbols, hidden characters).</summary>
    public static string? Clean(string? typed)
    {
        if (string.IsNullOrWhiteSpace(typed) || typed.Length > 400) return null;
        var kept = new StringBuilder(typed.Length);
        foreach (var character in typed.Normalize(NormalizationForm.FormC))
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            // invisible characters and the ones that flip the direction of the text are not part of a name
            if (category is UnicodeCategory.Format or UnicodeCategory.Control) continue;
            if (char.IsWhiteSpace(character)) kept.Append(' ');
            // Latin letters only: a letter of another alphabet that looks like ours would make two names that read the same
            else if ((char.IsLetter(character) && character < 0x0250) || character is '\'' or '’' or '-' or '.') kept.Append(character);
            else return null;
        }

        var words = kept.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 2 || words.Any(word => !word.Any(char.IsLetter)) || words[0].Count(char.IsLetter) < 2) return null;
        var name = ProfileText.PersonName(string.Join(' ', words));
        return name.Length <= MaximumLength ? name : null;
    }

    /// <summary>
    /// The name typed is the one the HR wrote: the same first name, and the rest of one of them inside the other, so
    /// "Maria Souza" is "Maria das Graças de Souza". Accents, capitals and "da", "de", "dos" make no difference.
    /// </summary>
    public static bool IsSame(string typed, string official)
    {
        var one = Words(typed);
        var other = Words(official);
        if (one.Length < 2 || other.Length < 2 || one[0] != other[0]) return false;
        var rest = one[1..].ToHashSet(StringComparer.Ordinal);
        return rest.IsSubsetOf(other[1..]) || rest.IsSupersetOf(other[1..]);
    }

    private static string[] Words(string name) =>
        ProfileText.CatalogKey(name).Split(' ').Where(word => word.Length > 0 && !Particles.Contains(word)).ToArray();
}
