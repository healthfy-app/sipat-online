using System.Globalization;
using SipatOnline.Learning.Infrastructure.Videos;

namespace SipatOnline.Api.Hosting.Commands;

/// <summary>What the commands print for whoever runs them.</summary>
internal static class CommandWords
{
    public const string ConversionOff = "Ligue SipatOnline:VideoConversion:Enabled antes de converter.";

    public const string NoBucket = $"Configure {VideoStorageOptions.ProviderSetting}=R2 antes de copiar.";

    private const string Heavy = "PESADO";

    public static string Queued(int videos) => $"{videos} vídeos na fila de conversão.";

    public static string Copied(IReadOnlyList<CatalogVideoCopyLine> lines) =>
        $"{lines.Count(line => line.Copied)} de {lines.Count} vídeos copiados; {lines.Count(line => line.TooHeavy)} acima de {CatalogVideoCopier.HeavyMbps:0.#} Mbps ({Heavy}).";

    /// <summary>What became of one video.</summary>
    public static string Copy(CatalogVideoCopyLine line)
    {
        var rate = $"{line.Mbps.ToString("0.00", CultureInfo.InvariantCulture)} Mbps{(line.TooHeavy ? $"  {Heavy}" : string.Empty)}";
        return line.Status switch
        {
            CatalogVideoCopyStatus.Copied => $"copiado  {line.Title}  {rate}",
            CatalogVideoCopyStatus.SourceMissing => $"sem arquivo na origem  {line.Title}  {rate}",
            _ => $"falha ao copiar: {line.Error}  {line.Title}  {rate}"
        };
    }
}
