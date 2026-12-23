using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// Who writes, translates or speaks said "not now": the free allocation of the day is used up, or too many requests came
/// at once. It is not a fault of the video: the subtitles, translations and dubs wait, without spending one of their
/// attempts and without a warning per video, and the queue goes on by itself at <see cref="ResumeAt"/>.
/// </summary>
public sealed class EngineBusyException(string message, DateTimeOffset resumeAt, bool daily) : Exception(message)
{
    /// <summary>When to ask again.</summary>
    public DateTimeOffset ResumeAt { get; } = resumeAt;

    /// <summary>The free allocation of the day is used up, not just a burst.</summary>
    public bool Daily { get; } = daily;
}
