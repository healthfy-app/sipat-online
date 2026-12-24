using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Captions;

/// <summary>The words <see cref="CaptionNoise"/> is made of, whatever their capitals and accents.</summary>
internal static class CaptionNoiseWords
{
    public static readonly HashSet<string> Labels = Words("música aplausos risos silêncio");

    /// <summary>What a credit thanks somebody for; it starts with one of these.</summary>
    public static readonly HashSet<string> Work = Words(
        "legenda legendas legendado legendada legendados legendadas legendagem transcrição transcrições transcrito transcrita");

    /// <summary>What else is in one, besides the names.</summary>
    public static readonly HashSet<string> Around = Words(
        "e de da do das dos em por pelo pela comunidade português automática automáticas " +
        "feito feita feitas criada criadas realizada realizadas tradução revisão sincronização");

    private static HashSet<string> Words(string words) => new(words.Split(' '), Portuguese.SameWord);
}
