namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The links for the next parts of an upload of the company.</summary>
public sealed record SignCompanyUploadPartsCommand(Guid VideoId, string? UploadId, IReadOnlyList<int>? PartNumbers);
