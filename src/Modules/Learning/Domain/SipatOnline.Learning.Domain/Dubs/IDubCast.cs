using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>Who says each sentence of a dub: everybody in one voice (<see cref="OneVoice"/>) or each person in their own (<see cref="VideoCast"/>).</summary>
public interface IDubCast
{
    /// <summary>What there is to speak, in order.</summary>
    IReadOnlyList<DubLine> LinesOf(IReadOnlyList<CaptionCue> cues);
}
