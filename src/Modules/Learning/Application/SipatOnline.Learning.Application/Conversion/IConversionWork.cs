using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>One video on the bench: its original and the versions made from it.</summary>
public interface IConversionWork : IDisposable
{
    /// <summary>Brings the original in; false when it is gone.</summary>
    Task<bool> BringOriginalAsync(CancellationToken cancellationToken);

    /// <summary>How many lines tall the original is; null when it cannot be told.</summary>
    Task<int?> OriginalLinesAsync(CancellationToken cancellationToken);

    /// <summary>Makes a version from the original; null when it worked, otherwise why it did not.</summary>
    Task<ConversionError?> MakeAsync(VideoRendition rendition, CancellationToken cancellationToken);

    /// <summary>What the 720p made here is like.</summary>
    Task<MadeVideo> InspectAsync(CancellationToken cancellationToken);

    /// <summary>Keeps a version made here as the video's.</summary>
    Task StoreAsync(VideoRendition rendition, CancellationToken cancellationToken);
}
