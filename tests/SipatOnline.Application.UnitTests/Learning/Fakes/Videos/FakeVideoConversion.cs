using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>The conversion, on or off; what it was asked goes to the journal.</summary>
internal sealed class FakeVideoConversion(List<string> journal, bool enabled) : IVideoConversionQueue
{
    public bool IsEnabled => enabled;

    public Task<Result<StoredPlatformVideo>> SaveSourceAsync(
        Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken)
    {
        journal.Add("conversion:source");
        return Task.FromResult(Result<StoredPlatformVideo>.Success(new StoredPlatformVideo(contentType, declaredSize)));
    }

    public Task EnqueueAsync(Guid videoId, CancellationToken cancellationToken)
    {
        journal.Add("conversion:enqueue");
        return Task.CompletedTask;
    }

    public void Wake() => journal.Add("conversion:wake");

    public Task DiscardSourceAsync(Guid videoId, CancellationToken cancellationToken)
    {
        journal.Add("conversion:discard");
        return Task.CompletedTask;
    }
}
