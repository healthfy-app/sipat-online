namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

/// <summary>A subject area of the library (Alimentação, Postura...), kept by the platform operator.</summary>
public sealed class CourseCategoryEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Position { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
