namespace SipatOnline.Learning.Application.Captions;

/// <summary>The WebVTT files of the subtitles.</summary>
public interface ICaptionFileFormat
{
    /// <summary>The file written again the player's way, or null when it has no cue to show.</summary>
    string? Normalize(string vtt);
}
