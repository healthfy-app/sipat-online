namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

/// <summary>
/// An upload a company opened straight to the bucket. The bucket only knows the video id, so this row says whose it is:
/// only that company sends the parts, concludes or gives it up. It stays after the conclusion, so a conclusion asked
/// again is answered "already concluded"; it goes when the upload is given up or refused for lack of room.
/// </summary>
public sealed class CompanyVideoUploadEntity
{
    public Guid VideoId { get; set; }

    public Guid TenantId { get; set; }

    public DateTimeOffset StartedAt { get; set; }
}
