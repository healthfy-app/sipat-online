using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>The subtitles and the dubs as they are kept, for the panels and the player.</summary>
public interface IVideoCaptionRows
{
    /// <summary>
    /// The WebVTT of a video in one language, or null while it has none. Subtitles turned off count as none, unless
    /// <paramref name="includeDisabled"/> (the operation downloading the file).
    /// </summary>
    Task<string?> VttAsync(Guid videoId, string language, bool includeDisabled, CancellationToken cancellationToken);

    /// <summary>The subtitles of a video in every language it has, by language.</summary>
    Task<IReadOnlyList<CaptionRow>> OfVideoAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>The dubs of a video, by language.</summary>
    Task<IReadOnlyList<DubRow>> DubsOfVideoAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>Every video of ours that is ready to play, in any order.</summary>
    Task<IReadOnlyList<LibraryCaptionRow>> LibraryAsync(CancellationToken cancellationToken);

    Task<CaptionCounts> CountsAsync(CancellationToken cancellationToken);

    /// <summary>What a video is called; null when it was deleted.</summary>
    Task<string?> TitleAsync(Guid videoId, CancellationToken cancellationToken);
}
