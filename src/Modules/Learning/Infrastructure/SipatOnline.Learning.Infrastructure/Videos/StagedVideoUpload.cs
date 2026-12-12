using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using Amazon.S3;
using Amazon.S3.Model;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>A validated upload waiting in a temporary file; disposing deletes the file.</summary>
internal sealed class StagedVideoUpload(string path, long sizeBytes) : IDisposable
{
    public string Path { get; } = path;

    public long SizeBytes { get; } = sizeBytes;

    public void Dispose()
    {
        if (File.Exists(Path))
        {
            File.Delete(Path);
        }
    }
}
