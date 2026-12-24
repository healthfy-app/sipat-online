using SipatOnline.Learning.Application.Videos.Playing;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>A video the company sends through the API in one form.</summary>
public sealed record UploadCompanyVideoCommand(VideoFile File, string? Title, long DurationMilliseconds);
