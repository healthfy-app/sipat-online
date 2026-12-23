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

/// <summary>A validated upload waiting in a temporary file; disposing deletes the file, if it was not given a place of its own.</summary>
internal sealed class StagedVideoUpload(string path, long sizeBytes) : IDisposable
{
    public string Path { get; } = path;

    public long SizeBytes { get; } = sizeBytes;

    public void Dispose() => File.Delete(Path);
}
