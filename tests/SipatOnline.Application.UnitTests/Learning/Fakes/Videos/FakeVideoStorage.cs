using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>
/// A storage that keeps every link it signs and how long each was asked to last, and every file it opens; without links it
/// is one that serves through the API. The files saved and deleted go to the journal.
/// </summary>
internal sealed class FakeVideoStorage(bool givesLinks = true, List<string>? journal = null) : IPlatformCourseVideoStorage
{
    public List<(Guid VideoId, VideoRendition Rendition, TimeSpan ValidFor)> Links { get; } = [];

    public List<(Guid VideoId, VideoRendition Rendition, long? From, long? To)> Opened { get; } = [];

    /// <summary>What a file sent here is refused with, when it is.</summary>
    public DomainError? Refuses { get; init; }

    public Uri? PlaybackOrigin => null;

    public Task<Uri?> GetPlaybackUrlAsync(Guid videoId, VideoRendition rendition, TimeSpan validFor, CancellationToken cancellationToken)
    {
        Links.Add((videoId, rendition, validFor));
        return Task.FromResult(givesLinks ? new Uri($"https://videos.example/{videoId:N}/{rendition}") : null);
    }

    public Task<Result<StoredPlatformVideo>> SaveAsync(
        Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken)
    {
        if (Refuses is { } error) return Task.FromResult(Result<StoredPlatformVideo>.Failure(error));
        journal?.Add("storage:save");
        return Task.FromResult(Result<StoredPlatformVideo>.Success(new StoredPlatformVideo(contentType, declaredSize)));
    }

    public Task DeleteAsync(Guid videoId, CancellationToken cancellationToken)
    {
        journal?.Add("storage:delete");
        return Task.CompletedTask;
    }

    public Task SaveRenditionAsync(Guid videoId, VideoRendition rendition, string filePath, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<Stream?> OpenReadAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<VideoByteRange?> OpenRangeAsync(Guid videoId, VideoRendition rendition, long? from, long? to, CancellationToken cancellationToken)
    {
        Opened.Add((videoId, rendition, from, to));
        return Task.FromResult<VideoByteRange?>(new VideoByteRange(Stream.Null, from ?? 0, to ?? 99, TotalLength: 100));
    }
}
