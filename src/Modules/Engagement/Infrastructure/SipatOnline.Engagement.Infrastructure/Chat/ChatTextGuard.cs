using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>
/// What a message is turned into before it is kept. Texts made to freeze a phone ("trava zap") are piles of accents on
/// one letter, invisible characters, characters that flip the direction of the text, endless lines and walls of emoji:
/// the first three are taken out, the others refused. Links are refused, since a chat nobody vetted is how a scam or
/// malware spreads. The text is always shown as text and reaches the database as a parameter, so it is never code.
/// </summary>
public static partial class ChatTextGuard
{
    public const int MaximumLines = 30;
    public const int MaximumSymbols = 60;
    private const int MaximumMarks = 2;
    private const int MaximumRepeated = 20;

    public static string Clean(string? text)
    {
        var clean = new StringBuilder();
        var marks = 0;
        var repeated = 0;
        var blankLines = 0;
        var previous = default(Rune);
        // a broken half of a character comes out of EnumerateRunes as U+FFFD, so what is kept is always valid text
        foreach (var rune in (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            if (rune.Value == '\n')
            {
                if (++blankLines > 2) continue;
                marks = 0;
                repeated = 0;
                previous = rune;
                clean.Append('\n');
                continue;
            }

            if (rune.Value == '\t') clean.Append(' ');
            if (category is UnicodeCategory.Control or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator) continue;
            // invisible and direction characters go; the joiner stays only where it makes an emoji
            if (category is UnicodeCategory.Format && !(rune.Value == 0x200D && Rune.GetUnicodeCategory(previous) is UnicodeCategory.OtherSymbol or UnicodeCategory.ModifierSymbol or UnicodeCategory.NonSpacingMark)) continue;
            // letters with nothing to see, used to send "empty" walls
            if (rune.Value is 0x115F or 0x1160 or 0x3164 or 0xFFA0 or 0x2800) continue;
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark)
            {
                if (++marks > MaximumMarks) continue;
            }
            else
            {
                marks = 0;
                repeated = rune == previous ? repeated + 1 : 0;
                if (repeated >= MaximumRepeated) continue;
            }

            if (!Rune.IsWhiteSpace(rune)) blankLines = 0;
            previous = rune;
            clean.Append(rune.ToString());
        }

        return clean.ToString().Normalize(NormalizationForm.FormC).Trim();
    }

    /// <summary>Why a cleaned text cannot be sent, or null when it can. <paramref name="place"/>: who refuses a link, as it is said.</summary>
    public static string? Refusal(string text, string place = "o chat não aceita")
    {
        if (text.Count(character => character == '\n') >= MaximumLines)
            return $"O texto tem linhas demais (até {MaximumLines}).";
        if (text.EnumerateRunes().Count(rune => Rune.GetUnicodeCategory(rune) is UnicodeCategory.OtherSymbol) > MaximumSymbols)
            return $"O texto tem emojis demais (até {MaximumSymbols}).";
        // the compatibility form, so a link in full-width or fancy letters is still a link
        if (Link().IsMatch(text.Normalize(NormalizationForm.FormKC)))
            return $"Por segurança, {place} links nem e-mails. Escreva sem o endereço.";
        return null;
    }

    [GeneratedRegex(@"(?:[a-z][a-z0-9+.-]{1,15}://|(?:javascript|vbscript|mailto|intent):\S|\bwww\s?\.|\b[a-z0-9](?:[a-z0-9-]{0,62})[.](?:com|net|org|br|app|xyz|top|site|online|shop|store|link|click|info|biz|io|me|ly|gl|gg|ru|cn|tk|ml|ga|cf|live|club|vip|icu|apk|exe|zip|rar|bat|scr|msi)\b|\b\d{1,3}(?:\.\d{1,3}){3}(?::\d+|/)|\S+@\S+\.\S+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex Link();
}
