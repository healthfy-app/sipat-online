using System.Globalization;
using System.Text;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// What the bank answered, in the words of the banks' own table (Abecs 021), turned into what the buyer can do about it.
/// The words themselves stay here: they are not for the buyer's page.
/// </summary>
internal static class PicPayCardRefusal
{
    private const int LongestCode = 8;

    public static CardRefusal Of(PicPayCharge charge)
    {
        var words = Plain(charge.Transactions is [{ Credit.ReasonMessage: { } message }, ..] ? message : string.Empty);
        // "do not try again" comes together with other words, and is the one that counts
        if (words.Contains("NAO TENTE", StringComparison.Ordinal)) return CardRefusal.NeverThisCard;
        if (words.Contains("VERIFIQUE", StringComparison.Ordinal)) return CardRefusal.WrongData;
        if (words.Contains("CONTATE", StringComparison.Ordinal)) return CardRefusal.CallBank;
        return words.Contains("TENTE MAIS TARDE", StringComparison.Ordinal) || words.Contains("FALHA DE COMUNICACAO", StringComparison.Ordinal)
            ? CardRefusal.BankAway
            : CardRefusal.Declined;
    }

    /// <summary>The code of the refusal for the log, as 51: only a short code, since what goes to a log is not taken on trust.</summary>
    public static string CodeOf(PicPayCharge charge) =>
        charge.Transactions is [{ Credit.ReasonCode: { Length: > 0 and <= LongestCode } code }, ..] && code.All(char.IsAsciiLetterOrDigit)
            ? code
            : "sem código";

    /// <summary>In capitals and without accents: some write the table with them and some without.</summary>
    private static string Plain(string text) => new string(
        [.. text.Normalize(NormalizationForm.FormD).Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)])
        .ToUpperInvariant();
}
