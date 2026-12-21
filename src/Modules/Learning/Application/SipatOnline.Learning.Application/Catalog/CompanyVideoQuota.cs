namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// The room a company has for the videos it sends itself (the plan with internal videos). Learning is the only module
/// that uses it, so the rule lives here and not in the BuildingBlocks.
/// </summary>
public static class CompanyVideoQuota
{
    /// <summary>20 GB, unless the operation set another for the company.</summary>
    public const long StandardBytes = 20L * 1024 * 1024 * 1024;

    public static long For(long? configured) => configured is > 0 ? configured.Value : StandardBytes;

    /// <summary>Whether <paramref name="adding"/> more bytes fit beside the <paramref name="used"/> ones.</summary>
    public static bool Fits(long used, long adding, long quota) => used + adding <= quota;

    /// <summary>What the company is told when a video does not fit.</summary>
    public static string Exceeded(long used, long quota) =>
        $"Não há espaço para este vídeo: a sua empresa usa {Gigabytes(used)} de {Gigabytes(quota)}. Exclua vídeos que não usa mais ou fale com a operação.";

    private static string Gigabytes(long bytes) =>
        (bytes / (1024d * 1024 * 1024)).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + " GB";
}
