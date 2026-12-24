namespace SipatOnline.Learning.Application.Videos;

/// <param name="OwnerId">The company that adds it as its own; none for the operation.</param>
public sealed record RegisterExternalVideoCommand(string? Provider, string? Url, string? Title, long? DurationMilliseconds, Guid? OwnerId = null);
