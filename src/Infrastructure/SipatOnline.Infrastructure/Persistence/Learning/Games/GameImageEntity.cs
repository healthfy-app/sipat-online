namespace SipatOnline.Infrastructure.Persistence.Learning.Games;

/// <summary>A picture sent for a game (the puzzle's image); the game keeps only its address.</summary>
public sealed class GameImageEntity
{
    public Guid Id { get; set; }

    public string ContentType { get; set; } = string.Empty;

    public byte[] Data { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; }
}
