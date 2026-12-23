
namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>The versions of a video by the name the player asks for them.</summary>
public static class VideoRenditions
{
    private const string Hd720 = "720p";
    private const string Sd480 = "480p";
    private const string Fhd1080 = "1080p";

    /// <summary>The version a "quality" asks for: none (or 720p) is the 720p every video has; an unknown one is null.</summary>
    public static VideoRendition? FromQuality(string? quality) => quality switch
    {
        null or "" or Hd720 => VideoRendition.Hd720,
        Sd480 => VideoRendition.Sd480,
        Fhd1080 => VideoRendition.Fhd1080,
        _ => null,
    };

    /// <summary>What a version of the picture is called; null for a sound.</summary>
    public static string? QualityOf(VideoRendition rendition) => rendition switch
    {
        VideoRendition.Hd720 => Hd720,
        VideoRendition.Sd480 => Sd480,
        VideoRendition.Fhd1080 => Fhd1080,
        _ => null,
    };

    /// <summary>The type of the file of a version: every one is made here, as MP4, except the 720p, which may be the file that was sent.</summary>
    public static string ContentType(VideoRendition rendition, string? sentAs) => rendition switch
    {
        VideoRendition.Hd720 when sentAs is not null => sentAs,
        VideoRendition.DubEs => "audio/mp4",
        _ => "video/mp4",
    };
}
