namespace SipatOnline.Infrastructure.Persistence.Learning.Draws;

/// <summary>An end-of-training prize draw of one company (see <c>SipatOnline.Learning.Application.Draws.PrizeDraw</c>).</summary>
public sealed class PrizeDrawEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid SipatEventId { get; set; }

    public int Mode { get; set; }

    public int Rule { get; set; }

    public int Chances { get; set; }

    public int Prizes { get; set; }

    /// <summary>What each prize is, one per line in prize order; empty when none was named.</summary>
    public string PrizeNames { get; set; } = string.Empty;

    /// <summary>The fingerprint of the urn when the draw started (see DrawRules.UrnCode).</summary>
    public string UrnCode { get; set; } = string.Empty;

    /// <summary>The units in the draw, as their ids joined by commas; empty is the whole company.</summary>
    public string UnitIds { get; set; } = string.Empty;

    public int Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTimeOffset? PublishedAt { get; set; }

    /// <summary>A draw set ahead: its name, the day of the training (its id) and the hour, in Brasília; null for one made by hand.</summary>
    public string? Name { get; set; }

    public Guid? DayId { get; set; }

    public TimeOnly? Time { get; set; }
}
