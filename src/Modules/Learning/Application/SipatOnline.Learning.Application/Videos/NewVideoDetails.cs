namespace SipatOnline.Learning.Application.Videos;

/// <summary>What is said of a video being sent.</summary>
/// <param name="CourseId">The training it also joins, at the end.</param>
/// <param name="OwnerId">The company that sends it as its own; none for the operation.</param>
public sealed record NewVideoDetails(string? Title, long DurationMilliseconds, Guid? CourseId = null, Guid? OwnerId = null);
