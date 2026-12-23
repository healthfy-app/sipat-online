namespace SipatOnline.Infrastructure.Persistence.Learning.Draws;

/// <summary>The photo of one prize of a draw (1 is the first), kept with the draw and never changed.</summary>
public sealed class PrizeDrawPhotoEntity
{
    public Guid DrawId { get; set; }

    public int Prize { get; set; }

    public Guid TenantId { get; set; }

    public byte[] Data { get; set; } = [];

    public string ContentType { get; set; } = string.Empty;
}
