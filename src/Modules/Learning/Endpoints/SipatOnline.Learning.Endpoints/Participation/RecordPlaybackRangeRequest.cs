namespace SipatOnline.Learning.Endpoints.Participation;

public sealed record RecordPlaybackRangeRequest(
    Guid SessionId,
    long StartMilliseconds,
    long EndMilliseconds,
    long PositionMilliseconds);
