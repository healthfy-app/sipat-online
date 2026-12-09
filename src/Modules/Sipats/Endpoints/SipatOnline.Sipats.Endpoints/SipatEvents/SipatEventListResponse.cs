namespace SipatOnline.Sipats.Endpoints.SipatEvents;

public sealed record SipatEventListResponse(
    int Offset,
    int Limit,
    int TotalCount,
    IReadOnlyList<SipatEventResponse> Items);
