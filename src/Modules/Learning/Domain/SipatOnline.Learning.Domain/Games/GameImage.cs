namespace SipatOnline.Learning.Domain.Games;

/// <summary>A picture sent for a game (a puzzle, a scene with risks). The game keeps only its address, which never changes: another picture is another address.</summary>
public sealed record GameImage(Guid Id, string ContentType, byte[] Data, DateTimeOffset CreatedAt);
