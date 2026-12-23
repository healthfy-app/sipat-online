using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>A storage that only signs links, and says how long each was asked to last; without links it is one that serves through the API.</summary>
internal sealed class FakeVideoStorage(bool givesLinks = true) : IPlatformCourseVideoStorage
{
    public List<(Guid VideoId, VideoRendition Rendition, TimeSpan ValidFor)> Links { get; } = [];

    public Uri? PlaybackOrigin => null;

    public Task<Uri?> GetPlaybackUrlAsync(Guid videoId, VideoRendition rendition, TimeSpan validFor, CancellationToken cancellationToken)
    {
        Links.Add((videoId, rendition, validFor));
        return Task.FromResult(givesLinks ? new Uri($"https://videos.example/{videoId:N}/{rendition}") : null);
    }

    public Task<Result<StoredPlatformVideo>> SaveAsync(
        Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task SaveRenditionAsync(Guid videoId, VideoRendition rendition, string filePath, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<Stream?> OpenReadAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<VideoByteRange?> OpenRangeAsync(
        Guid videoId, VideoRendition rendition, long? from, long? to, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task DeleteAsync(Guid videoId, CancellationToken cancellationToken) => throw new NotSupportedException();
}
