namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>The browser finished sending the file of <paramref name="VideoId"/> to the bucket.</summary>
public sealed record CompleteCompanyVideoUploadCommand(Guid VideoId, string? Title, long DurationMilliseconds);
