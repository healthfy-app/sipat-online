using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>One sentence of a dub and the voice that says it.</summary>
public sealed record DubLine(CaptionSentence Sentence, DubRole Role);
