namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>Takes the picture off one of the company's own videos.</summary>
public sealed record RemoveCompanyVideoPictureCommand(Guid VideoId);
