using System.Globalization;
using SipatOnline.Infrastructure;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Infrastructure.Videos;

namespace SipatOnline.Api.Hosting.Commands;

/// <summary>The library's videos from the machine's folder to R2, one line for each; it fails when any was left behind.</summary>
internal static class CopyVideosToR2Command
{
    public const string Argument = "--copy-videos-to-r2";

    public static async Task<int> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        if (!string.Equals(configuration["SipatOnline:VideoStorage:Provider"], "R2", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Configure SipatOnline:VideoStorage:Provider=R2 antes de copiar.");
            return 1;
        }

        var source = new FilePlatformCourseVideoStorage(
            configuration["SipatOnline:PlatformCatalog:StoragePath"],
            services.GetRequiredService<IHostEnvironment>().IsDevelopment());
        var copier = new CatalogVideoCopier(
            services.GetRequiredService<PlatformDbContext>(),
            source,
            services.GetRequiredService<IPlatformCourseVideoStorage>());
        var lines = await copier.CopyAllAsync(cancellationToken);
        foreach (var line in lines) Console.WriteLine(Describe(line));

        var copied = lines.Count(line => line.Copied);
        var heavy = lines.Count(line => line.TooHeavy);
        Console.WriteLine($"{copied} de {lines.Count} vídeos copiados; {heavy} acima de {CatalogVideoCopier.HeavyMbps:0.#} Mbps (PESADO).");
        return copied == lines.Count ? 0 : 1;
    }

    private static string Describe(CatalogVideoCopyLine line)
    {
        var rate = $"{line.Mbps.ToString("0.00", CultureInfo.InvariantCulture)} Mbps{(line.TooHeavy ? "  PESADO" : string.Empty)}";
        return line.Status switch
        {
            CatalogVideoCopyStatus.Copied => $"copiado  {line.Title}  {rate}",
            CatalogVideoCopyStatus.SourceMissing => $"sem arquivo na origem  {line.Title}  {rate}",
            _ => $"falha ao copiar: {line.Error}  {line.Title}  {rate}"
        };
    }
}
