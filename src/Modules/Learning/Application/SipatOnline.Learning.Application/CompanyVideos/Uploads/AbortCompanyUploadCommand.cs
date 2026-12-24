namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>The company gives up an upload.</summary>
public sealed record AbortCompanyUploadCommand(Guid VideoId, string? UploadId);
