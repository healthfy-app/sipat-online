namespace SipatOnline.Engagement.Contracts;

/// <summary>A comment under a video, or an answer to one; one taken away is told as such.</summary>
public sealed record SaidOnVideo(DateTimeOffset SentAt, string VideoTitle, string Body, bool Removed);
