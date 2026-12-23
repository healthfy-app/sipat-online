using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>A video the company sends through the API in one form.</summary>
public sealed record UploadCompanyVideoCommand(VideoFile File, string? Title, long DurationMilliseconds);
