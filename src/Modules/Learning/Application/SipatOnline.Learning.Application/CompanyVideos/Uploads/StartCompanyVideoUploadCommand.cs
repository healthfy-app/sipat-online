namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>The company asks how to send a video of this type and size.</summary>
public sealed record StartCompanyVideoUploadCommand(string? ContentType, long SizeBytes);
