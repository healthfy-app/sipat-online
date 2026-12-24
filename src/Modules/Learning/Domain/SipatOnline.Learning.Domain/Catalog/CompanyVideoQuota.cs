using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>
/// The room a company has for the videos it sends itself (the plan with internal videos). Learning is the only module
/// that uses it, so the rule lives here and not in the BuildingBlocks.
/// </summary>
public static class CompanyVideoQuota
{
    /// <summary>20 GB, unless the operation set another for the company.</summary>
    public const long StandardBytes = 20L * BytesPerGigabyte;

    public const int MinimumGigabytes = 1;

    public const int MaximumGigabytes = 2000;

    private const long BytesPerGigabyte = 1024L * 1024 * 1024;

    public static long For(long? configured) => configured is > 0 ? configured.Value : StandardBytes;

    /// <summary>Whether the operation may give a company this room.</summary>
    public static bool CanBe(int gigabytes) => gigabytes is >= MinimumGigabytes and <= MaximumGigabytes;

    public static long InBytes(int gigabytes) => gigabytes * BytesPerGigabyte;

    /// <summary>What the company is told when a video does not fit.</summary>
    public static string Exceeded(long used, long quota) =>
        $"Não há espaço para este vídeo: a sua empresa usa {Gigabytes(used)} de {Gigabytes(quota)}. Exclua vídeos que não usa mais ou fale com a operação.";

    private static string Gigabytes(long bytes) =>
        (bytes / (double)BytesPerGigabyte).ToString("0.#", Portuguese.Culture) + " GB";
}
