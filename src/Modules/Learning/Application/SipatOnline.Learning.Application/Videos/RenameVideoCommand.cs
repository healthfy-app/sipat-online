namespace SipatOnline.Learning.Application.Videos;

/// <param name="OwnerId">The company that changes one of its own; none for the operation, which changes any.</param>
public sealed record RenameVideoCommand(Guid VideoId, string? Title, Guid? OwnerId = null);
