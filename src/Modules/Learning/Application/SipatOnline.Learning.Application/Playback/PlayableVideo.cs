using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>A video as it can be played.</summary>
/// <param name="IsReady">Its file was converted.</param>
/// <param name="HasSd480">There is a lighter version of it.</param>
/// <param name="HasFhd1080">There is a sharper version of it.</param>
public sealed record PlayableVideo(Guid Id, bool IsReady, string ContentType, long DurationMilliseconds, bool HasSd480, bool HasFhd1080)
{
    /// <summary>The versions it has, the best first. The 720p is always there.</summary>
    public IReadOnlyList<VideoRendition> Versions
    {
        get
        {
            var versions = new List<VideoRendition>(3);
            if (HasFhd1080) versions.Add(VideoRendition.Fhd1080);
            versions.Add(VideoRendition.Hd720);
            if (HasSd480) versions.Add(VideoRendition.Sd480);
            return versions;
        }
    }
}
