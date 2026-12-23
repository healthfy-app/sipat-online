namespace SipatOnline.Infrastructure.Persistence.Learning.Draws;

/// <summary>One thing that happened in a draw, in order: a winner, an absent winner or a round skipped.</summary>
public sealed class PrizeDrawPickEntity
{
    public Guid DrawId { get; set; }

    /// <summary>Its place in the draw: two picks never take the same one (two clicks at once).</summary>
    public int Order { get; set; }

    public Guid TenantId { get; set; }

    public int Round { get; set; }

    public Guid? ParticipantId { get; set; }

    public int Kind { get; set; }

    public DateTimeOffset At { get; set; }

    /// <summary>Of a winner: the ticket drawn (from 0) among the <see cref="Tickets"/> of the round's urn.</summary>
    public int? Ticket { get; set; }

    public int? Tickets { get; set; }

    /// <summary>Who did it: the administrator, coordinator or operator.</summary>
    public string? By { get; set; }
}
