using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>Files the size of a video, read and written from end to end without holding a thread of the server meanwhile.</summary>
internal static class BigFile
{
    public const int BufferSize = 81_920;

    public static FileStream Create(string path) => new(
        path, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);

    /// <summary>Open to be read: whoever reads it holds back nobody who takes it out or puts another in its place.</summary>
    public static FileStream Open(string path) => new(
        path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);

    public static async Task CopyAsync(string from, string to, CancellationToken cancellationToken)
    {
        await using var source = Open(from);
        await using var target = Create(to);
        await source.CopyToAsync(target, BufferSize, cancellationToken);
    }
}
