namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>
/// A library video made private to a company. A video with no row is public; with rows, only those companies see it
/// and can put it in a training.
/// </summary>
public sealed class CompanyVideoEntity
{
    public Guid VideoId { get; set; }

    public Guid TenantId { get; set; }
}
