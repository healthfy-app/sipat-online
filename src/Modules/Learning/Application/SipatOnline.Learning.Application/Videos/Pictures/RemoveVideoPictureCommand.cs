namespace SipatOnline.Learning.Application.Videos.Pictures;

/// <param name="OwnerId">The company that changes one of its own; none for the operation, which changes any.</param>
public sealed record RemoveVideoPictureCommand(Guid VideoId, Guid? OwnerId = null);
