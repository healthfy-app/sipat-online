namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>A YouTube or Vimeo video the company adds as its own.</summary>
public sealed record RegisterCompanyExternalVideoCommand(string? Provider, string? Url, string? Title, long? DurationMilliseconds);
