using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// How a file of a video reaches who watches: the signed <paramref name="Link"/> to follow or, without one, this version
/// of the file, which the API hands over itself.
/// </summary>
/// <param name="ContentType">The type the video was sent with: the one of its 720p.</param>
/// <param name="ThroughServer">The player asked for it through the API, as opposed to a storage that has no links to give.</param>
public sealed record VideoDelivery(Guid VideoId, VideoRendition Rendition, string ContentType, Uri? Link, bool ThroughServer);
