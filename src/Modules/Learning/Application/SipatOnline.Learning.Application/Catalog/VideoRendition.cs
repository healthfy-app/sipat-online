namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// The versions kept for each library video. The 720p is always there (it is the video's main file). The 480p, for weak
/// connections, is made with it; a video from when it was not gains it at night. The 1080p exists when the original is
/// taller than 720 lines.
/// </summary>
public enum VideoRendition
{
    Hd720,
    Sd480,
    Fhd1080,
    /// <summary>Not a picture: the Spanish dub, sound only, kept and served the way the versions are.</summary>
    DubEs
}

public static class VideoRenditions
{
    /// <summary>The version a "quality" asks for: none (or 720p) is the 720p every video has; an unknown one is null.</summary>
    public static VideoRendition? FromQuality(string? quality) => quality switch
    {
        null or "" or "720p" => VideoRendition.Hd720,
        "480p" => VideoRendition.Sd480,
        "1080p" => VideoRendition.Fhd1080,
        _ => null,
    };
}
