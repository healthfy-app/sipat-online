namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>A null ticket: direct upload is off, the browser uses the API multipart form.</summary>
public sealed record ChunkedUploadOpening(ChunkedUploadStart? Ticket);
