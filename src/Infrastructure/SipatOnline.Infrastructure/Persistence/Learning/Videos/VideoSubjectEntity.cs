namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>
/// An assunto: a classification of the library videos, like a genre. Only a filter to find videos; it does not group
/// them into a training. The operator keeps a fixed list so the same subject is not spelled three ways.
/// </summary>
public sealed class VideoSubjectEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
