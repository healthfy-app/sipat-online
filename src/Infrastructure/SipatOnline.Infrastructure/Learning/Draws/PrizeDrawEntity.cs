namespace SipatOnline.Infrastructure.Learning.Draws;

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

    /// <summary>The units in the draw, as their ids joined by commas; empty is the whole company.</summary>
    public string UnitIds { get; set; } = string.Empty;

    public int Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTimeOffset? PublishedAt { get; set; }
}
