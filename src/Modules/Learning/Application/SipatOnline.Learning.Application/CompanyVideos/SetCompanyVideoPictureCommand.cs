namespace SipatOnline.Learning.Application.CompanyVideos;

/// <param name="Data">The image; none when the form came without it.</param>
public sealed record SetCompanyVideoPictureCommand(Guid VideoId, byte[]? Data);
