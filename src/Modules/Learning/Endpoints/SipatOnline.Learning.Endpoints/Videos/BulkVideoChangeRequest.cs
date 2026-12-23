using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Endpoints.Videos;

public sealed record BulkVideoChangeRequest(Guid[]? VideoIds, Guid[]? Add, Guid[]? Remove)
{
    internal BulkVideoChange ToChange() => BulkVideoChange.Of(VideoIds, Add, Remove);
}
