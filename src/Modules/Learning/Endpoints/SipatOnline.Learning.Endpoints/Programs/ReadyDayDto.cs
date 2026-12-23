namespace SipatOnline.Learning.Endpoints.Programs;

public sealed record ReadyDayDto(string Title, IReadOnlyList<Guid> VideoIds);
