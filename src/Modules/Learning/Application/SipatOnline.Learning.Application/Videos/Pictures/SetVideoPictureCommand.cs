namespace SipatOnline.Learning.Application.Videos.Pictures;

/// <param name="Data">The image; none when the form came without it.</param>
/// <param name="OwnerId">The company that changes one of its own; none for the operation, which changes any.</param>
public sealed record SetVideoPictureCommand(Guid VideoId, byte[]? Data, Guid? OwnerId = null);
