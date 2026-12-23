using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>
/// A file of a video on its way to who watches: the signed <paramref name="Link"/> to follow or, without one, the file
/// itself, which the API hands over.
/// </summary>
/// <param name="ContentType">The type of this version of the file.</param>
/// <param name="ThroughServer">The player asked for it through the API, as opposed to a storage that has no links to give.</param>
/// <param name="Open">
/// Opens the file between two positions, as <see cref="IPlatformCourseVideoStorage.OpenRangeAsync"/> does: without them it
/// is the whole file, and null when the storage does not have it.
/// </param>
public sealed record VideoDelivery(
    Guid VideoId,
    VideoRendition Rendition,
    string ContentType,
    Uri? Link,
    bool ThroughServer,
    Func<long?, long?, CancellationToken, Task<VideoByteRange?>> Open);
