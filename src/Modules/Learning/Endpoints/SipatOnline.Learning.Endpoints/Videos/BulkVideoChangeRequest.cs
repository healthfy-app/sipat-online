namespace SipatOnline.Learning.Endpoints.Videos;

public sealed record BulkVideoChangeRequest(Guid[]? VideoIds, Guid[]? Add, Guid[]? Remove);
