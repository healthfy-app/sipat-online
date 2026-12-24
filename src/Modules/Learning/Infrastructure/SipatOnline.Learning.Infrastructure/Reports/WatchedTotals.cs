namespace SipatOnline.Learning.Infrastructure.Reports;

/// <summary>What a person watched of a day, added up by the database.</summary>
internal sealed class WatchedTotals
{
    public Guid ParticipantId { get; init; }

    public Guid RevisionId { get; init; }

    public int Completed { get; init; }

    public long Watched { get; init; }

    public DateTimeOffset? LastCompletedAt { get; init; }

    public DateTimeOffset? LastAccessedAt { get; init; }
}
