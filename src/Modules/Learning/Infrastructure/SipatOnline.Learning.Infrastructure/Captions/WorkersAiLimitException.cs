using System.Net;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// Workers AI said "not now" (429): the free daily allocation is used up, or too many requests came at once. It is not a
/// fault of the video: the subtitles, translations and dubs wait, without spending one of their attempts and without a
/// warning per video, and the queue goes on by itself at <see cref="ResumeAt"/>.
/// </summary>
public sealed class WorkersAiLimitException(string message, DateTimeOffset resumeAt, bool daily)
    : HttpRequestException(message, null, HttpStatusCode.TooManyRequests)
{
    /// <summary>When to ask again: the next 00:00 UTC (when the free allocation starts over), or in a few minutes.</summary>
    public DateTimeOffset ResumeAt { get; } = resumeAt;

    /// <summary>The free allocation of the day is used up (code 4006), not just a burst.</summary>
    public bool Daily { get; } = daily;
}
