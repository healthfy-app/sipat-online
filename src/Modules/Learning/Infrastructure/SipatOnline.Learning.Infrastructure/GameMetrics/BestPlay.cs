namespace SipatOnline.Learning.Infrastructure.GameMetrics;

/// <summary>What somebody made of a game: the best of every time they finished it, and when the last one was.</summary>
internal sealed class BestPlay
{
    public required Guid PersonId { get; init; }

    public required Guid CompanyId { get; init; }

    public required int Stars { get; init; }

    public required int Points { get; init; }

    public required DateTimeOffset Last { get; init; }
}
