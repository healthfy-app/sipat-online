namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>The company asks to send a video of this type and size in parts.</summary>
public sealed record StartCompanyChunkedUploadCommand(string? ContentType, long SizeBytes);
