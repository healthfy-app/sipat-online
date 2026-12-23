namespace SipatOnline.Learning.Application.Videos;

/// <summary>What the library shows of a video: its name, who plays it and since when it has its picture (null without one).</summary>
public sealed record LibraryLook(Guid Id, string Title, string Provider, DateTimeOffset? PictureUpdatedAt);
