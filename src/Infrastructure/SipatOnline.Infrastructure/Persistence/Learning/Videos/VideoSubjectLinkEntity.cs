namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>A video in an assunto; a video can be in several.</summary>
public sealed class VideoSubjectLinkEntity
{
    public Guid SubjectId { get; set; }

    public Guid VideoId { get; set; }
}
