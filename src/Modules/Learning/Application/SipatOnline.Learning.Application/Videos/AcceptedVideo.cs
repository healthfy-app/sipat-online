namespace SipatOnline.Learning.Application.Videos;

/// <summary>A video whose details were checked: only its file is left to look at.</summary>
public sealed record AcceptedVideo(string Title, long DurationMilliseconds, Guid? CourseId, Guid? OwnerId, Guid SentBy);
