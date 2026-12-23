namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class SipatProgramEntity
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>The days (title and course ids, in order) as JSON: a program is read and written whole.</summary>
    public string DaysJson { get; set; } = "[]";

    public DateTimeOffset CreatedAt { get; set; }
}
