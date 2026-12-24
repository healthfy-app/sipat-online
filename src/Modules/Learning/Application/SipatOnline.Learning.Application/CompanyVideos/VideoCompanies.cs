namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The companies a video is private to.</summary>
public sealed record VideoCompanies(Guid VideoId, IReadOnlyList<Guid> CompanyIds);
