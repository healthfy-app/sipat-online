using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints.Games;

public sealed record SetVideoCheckpointsRequest(IReadOnlyList<VideoCheckpointDto>? Items)
{
    internal IReadOnlyList<VideoCheckpoint>? ToCheckpoints() =>
        Items?.Select(item => new VideoCheckpoint(item.TimeMilliseconds, item.ModuleId)).ToArray();
}
