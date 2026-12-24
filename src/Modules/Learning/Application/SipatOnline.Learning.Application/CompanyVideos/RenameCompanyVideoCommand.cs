namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>A new name for one of the company's own videos.</summary>
public sealed record RenameCompanyVideoCommand(Guid VideoId, string? Title);
