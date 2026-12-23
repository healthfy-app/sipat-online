namespace SipatOnline.Learning.Endpoints.Programs;

/// <summary>A day of the board, as the screens read and send it.</summary>
public sealed record ProgramDayDto(
    Guid? Id,
    string? Title,
    DateOnly? Date,
    string? Subject,
    IReadOnlyList<Guid>? VideoIds,
    IReadOnlyList<Guid>? GameIds,
    IReadOnlyList<ProgramGamePlaceDto>? GamePlaces = null);
