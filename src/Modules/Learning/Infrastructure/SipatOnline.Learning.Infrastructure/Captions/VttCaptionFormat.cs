namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>A WebVTT file read cue by cue and written again the way the player wants it.</summary>
public sealed class VttCaptionFormat : ICaptionFileFormat
{
    public string? Normalize(string vtt)
    {
        var cues = CaptionSentences.Parse(vtt);
        return cues.Count == 0 ? null : CaptionCues.ToVtt(cues);
    }
}
