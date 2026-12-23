namespace SipatOnline.Learning.Application.Videos;

/// <summary>The browser finished sending the file of <paramref name="VideoId"/> to the bucket.</summary>
public sealed record CompleteVideoUploadCommand(Guid VideoId, NewVideoDetails Details);
