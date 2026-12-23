using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Infrastructure.Conversion;

namespace SipatOnline.Api.Hosting.Commands;

/// <summary>Queues the lighter copies the library's videos still lack. Only queues: the running API converts them, one at a time.</summary>
internal static class ConvertCatalogVideosCommand
{
    public const string Argument = "--convert-catalog-videos";

    public static async Task<int> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        if (!services.GetRequiredService<VideoConversionOptions>().Enabled)
        {
            Console.WriteLine("Ligue SipatOnline:VideoConversion:Enabled antes de converter.");
            return 1;
        }

        var queued = await services.GetRequiredService<ConversionQueue>().EnqueueMissingSd480Async(cancellationToken);
        Console.WriteLine($"{queued} vídeos na fila de conversão.");
        return 0;
    }
}
