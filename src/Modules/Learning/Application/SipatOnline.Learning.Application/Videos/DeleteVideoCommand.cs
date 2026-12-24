namespace SipatOnline.Learning.Application.Videos;

/// <summary>Takes a video out of the library, files included.</summary>
public sealed record DeleteVideoCommand(Guid VideoId);
