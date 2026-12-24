namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>Takes one of the company's own videos out of the library.</summary>
public sealed record DeleteCompanyVideoCommand(Guid VideoId);
