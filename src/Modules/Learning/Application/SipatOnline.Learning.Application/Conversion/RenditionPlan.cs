using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>
/// Which versions one conversion makes. A video that is already ready may be playing right now: rewriting its 720p would
/// answer the viewers' range requests from another encoding, so it only gains the 480p, made from that 720p. A new upload
/// becomes the 720p, the 480p (what a weak connection can carry: without it the player has nothing to step down to) and,
/// when its original is taller than 720 lines, the 1080p; made from a smaller original it would only be the 720p enlarged.
/// </summary>
public sealed record RenditionPlan(IReadOnlyList<VideoRendition> Renditions, bool AddsSd480Only, bool MakesFhd1080)
{
    /// <summary>The lines of the 720p: an original taller than this gains the 1080p as well.</summary>
    public const int HdLines = 720;

    /// <summary>A video already online: only the 480p, its 720p left as it is.</summary>
    public static RenditionPlan ForReadyVideo() => new([VideoRendition.Sd480], AddsSd480Only: true, MakesFhd1080: false);

    /// <summary>A new upload whose original is <paramref name="sourceLines"/> tall (null when it could not be read).</summary>
    public static RenditionPlan ForUpload(int? sourceLines) =>
        sourceLines > HdLines
            ? new([VideoRendition.Hd720, VideoRendition.Sd480, VideoRendition.Fhd1080], AddsSd480Only: false, MakesFhd1080: true)
            : new([VideoRendition.Hd720, VideoRendition.Sd480], AddsSd480Only: false, MakesFhd1080: false);
}
