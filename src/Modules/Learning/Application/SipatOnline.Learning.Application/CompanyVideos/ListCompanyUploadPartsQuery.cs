namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The parts of an upload of the company the bucket already holds.</summary>
public sealed record ListCompanyUploadPartsQuery(Guid VideoId, string? UploadId);
