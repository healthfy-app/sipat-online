namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>Every part of an upload of the company was sent.</summary>
public sealed record FinishCompanyUploadCommand(Guid VideoId, string? UploadId);
