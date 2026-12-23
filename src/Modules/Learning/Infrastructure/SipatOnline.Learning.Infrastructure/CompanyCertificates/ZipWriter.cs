using System.IO.Compression;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyCertificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.CompanyCertificates;

/// <summary>The .zip in a temporary file, erased as soon as its reader closes it.</summary>
public sealed class ZipWriter : IZipWriter
{
    private const int CopyBuffer = 81_920;

    public async Task<Stream> WriteAsync(IAsyncEnumerable<ZipItem> items, CancellationToken token)
    {
        var file = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, CopyBuffer,
            FileOptions.DeleteOnClose | FileOptions.Asynchronous);
        try
        {
            await FillAsync(file, items, token);
            file.Position = 0;
            return file;
        }
        catch
        {
            await file.DisposeAsync();
            throw;
        }
    }

    private static async Task FillAsync(Stream target, IAsyncEnumerable<ZipItem> items, CancellationToken token)
    {
        using var zip = new ZipArchive(target, ZipArchiveMode.Create, leaveOpen: true);
        await foreach (var item in items.WithCancellation(token))
        {
            await using var content = item.Content;
            await using var output = zip.CreateEntry(item.Name, CompressionLevel.Fastest).Open();
            await content.CopyToAsync(output, token);
        }
    }
}
