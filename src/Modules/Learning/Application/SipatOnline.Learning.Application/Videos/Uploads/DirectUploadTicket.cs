namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>A presigned PUT the operator's browser sends the original to; the Content-Type is part of the signature.</summary>
public sealed record DirectUploadTicket(Guid VideoId, Uri UploadUrl, string ContentType, DateTimeOffset ExpiresAt);
