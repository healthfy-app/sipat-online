using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Infrastructure.Signup;

/// <summary>
/// The key of a link: 15 drawn characters (75 bits), so it cannot be guessed, without the letters that are taken for one
/// another when read from a poster. Whoever types it may use capitals or not, with or without the dashes.
/// </summary>
public static class SignupKey
{
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    public const int Length = 15;

    public static string Generate() => RandomNumberGenerator.GetString(Alphabet, Length);

    /// <summary>What was typed as the key it stands for, or null when it cannot be one.</summary>
    public static string? Normalize(string? typed)
    {
        if (typed is null || typed.Length > 64) return null;
        var key = new StringBuilder(Length);
        foreach (var character in typed)
        {
            if (character is '-' or '–' or '—' or ' ') continue;
            var letter = char.ToUpperInvariant(character) switch { 'O' => '0', 'I' or 'L' => '1', var other => other };
            if (!Alphabet.Contains(letter) || key.Length == Length) return null;
            key.Append(letter);
        }

        return key.Length == Length ? key.ToString() : null;
    }

    public static string Hash(string key) => Sha256("sipat-signup-key:" + key);

    /// <summary>The key as it is read: three groups of five.</summary>
    public static string Shown(string key) => key.Length == Length ? $"{key[..5]}-{key[5..10]}-{key[10..]}" : key;

    /// <summary>Hash of the receipt a device drew (32 bytes in base64url), or null when it is not one.</summary>
    public static string? ReceiptHash(string? receipt) =>
        receipt is { Length: >= 40 and <= 64 } && receipt.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')
            ? Sha256("sipat-signup-receipt:" + receipt) : null;

    private static string Sha256(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}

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

/// <summary>
/// The password a person chooses for themselves. The login is the registration number, which colleagues know, so the
/// password is all there is: longer than what the platform asks of one the HR gives out (8 characters), and never one
/// anyone would try first.
/// </summary>
public static class SignupPassword
{
    public const int MinimumLength = 8;
    public const int MaximumLength = 128;

    private static readonly string[] Runs =
        ["0123456789", "9876543210", "abcdefghijklmnopqrstuvwxyz", "zyxwvutsrqponmlkjihgfedcba", "qwertyuiop", "asdfghjkl", "zxcvbnm", "1q2w3e4r5t6y", "q1w2e3r4t5y6"];

    private static readonly HashSet<string> Common = new(StringComparer.Ordinal)
    {
        "senha", "password", "mudar", "trocar", "brasil", "sipat", "sipatonline", "empresa", "trabalho", "seguranca", "acesso", "entrar", "usuario",
        "admin", "teste", "iloveyou", "teamo", "amor", "jesus", "jesuscristo", "deus", "deusefiel", "familia", "flamengo", "corinthians", "palmeiras",
        "saopaulo", "santos", "vasco", "gremio", "internacional", "cruzeiro", "atletico", "botafogo", "fluminense", "bahia", "futebol", "princesa",
        "estrela", "felicidade", "welcome", "qwerty", "asdfgh", "abc", "abcd"
    };

    /// <summary>Why the password cannot be used, or null when it can.</summary>
    public static string? Refusal(string? password, string login, string name)
    {
        if (password is null || password.Length < MinimumLength) return $"A senha precisa de pelo menos {MinimumLength} caracteres.";
        if (password.Length > MaximumLength) return $"A senha pode ter até {MaximumLength} caracteres.";
        return IsEasy(password, login, name) ? "Essa senha é fácil de adivinhar. Misture letras e números, sem usar o seu nome nem o seu login." : null;
    }

    private static bool IsEasy(string password, string login, string name)
    {
        var text = Fold(password);
        // one key, or two, over and over ("111111", "121212")
        if (text.Distinct().Count() <= 2) return true;
        if (Runs.Any(run => run.Contains(text, StringComparison.Ordinal))) return true;
        // a block repeated ("123123", "abcabc") or each key twice ("112233")
        for (var size = 1; size <= text.Length / 2; size++)
        {
            if (text.Length % size == 0 && Enumerable.Range(1, (text.Length / size) - 1).All(index => string.CompareOrdinal(text, 0, text, index * size, size) == 0)) return true;
        }

        if (text.Length % 2 == 0 && Enumerable.Range(0, text.Length / 2).All(index => text[index * 2] == text[(index * 2) + 1])) return true;

        var account = Fold(login);
        if (account.Length >= 4 && text.Contains(account, StringComparison.Ordinal)) return true;

        // a word anyone would try, or the person's own name, alone or with numbers and signs around it ("maria123", "Senha@2026")
        var word = new string(text.Where(char.IsLetter).ToArray());
        var names = Fold(name, keepSpaces: true).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return word.Length > 0 &&
            (Common.Contains(word) || names.Any(part => part.Length >= 3 && part == word) || word == string.Concat(names) ||
             (names.Length > 1 && word == names[0] + names[^1]));
    }

    private static string Fold(string value, bool keepSpaces = false)
    {
        var folded = new StringBuilder(value.Length);
        foreach (var character in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsWhiteSpace(character) && !keepSpaces) continue;
            folded.Append(char.ToLowerInvariant(character));
        }

        return folded.ToString();
    }
}
