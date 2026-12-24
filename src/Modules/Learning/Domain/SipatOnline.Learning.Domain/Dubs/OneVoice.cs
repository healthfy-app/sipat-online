using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>Everybody in the same voice: asked for by the operation, or what is left when the people cannot be told apart.</summary>
public sealed record OneVoice(string Voice) : IDubCast
{
    public IReadOnlyList<DubLine> LinesOf(IReadOnlyList<CaptionCue> cues) =>
        CaptionSentences.Join(cues).Select(sentence => new DubLine(sentence, DubRole.First(Voice))).ToList();
}
