using SipatOnline.Learning.Infrastructure.Videos;

namespace SipatOnline.Api.Hosting.Commands;

/// <summary>The library's videos from the machine's folder to R2, one line for each; it fails when any was left behind.</summary>
internal static class CopyVideosToR2Command
{
    public const string Argument = "--copy-videos-to-r2";

    public static async Task<int> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        if (!services.GetRequiredService<VideoStorageOptions>().InBucket)
        {
            Console.WriteLine(CommandWords.NoBucket);
            return 1;
        }

        var lines = await services.GetRequiredService<CatalogVideoCopier>().CopyAllAsync(cancellationToken);
        foreach (var line in lines) Console.WriteLine(CommandWords.Copy(line));
        Console.WriteLine(CommandWords.Copied(lines));
        return lines.All(line => line.Copied) ? 0 : 1;
    }
}
