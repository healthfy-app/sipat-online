namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlatformCourseCoverEntity
{
    public Guid CourseId { get; set; }

    public byte[] Data { get; set; } = [];
}
