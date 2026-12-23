namespace SipatOnline.Learning.Application.Captions;

/// <summary>How many videos went to the queue, and how far the library is now.</summary>
public sealed record MissingCaptionsAsked(int Asked, VideoCaptionProgress Progress);
