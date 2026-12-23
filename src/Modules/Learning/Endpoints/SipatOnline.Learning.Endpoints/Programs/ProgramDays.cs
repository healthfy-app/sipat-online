using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Endpoints.Programs;

/// <summary>The days of a board between the screens and the use cases, with where the board put each game.</summary>
internal static class ProgramDays
{
    public static ProgramDay[]? FromDays(this IReadOnlyList<ProgramDayDto>? days) =>
        days?.Select(day => new ProgramDay(day.Id ?? Guid.Empty, day.Title ?? string.Empty, day.Date, day.Subject,
            day.VideoIds ?? [], day.GameIds ?? [], day.GamePlaces?.Select(place => new ProgramGamePlace(place.GameId, place.AfterVideo)).ToArray())).ToArray();

    public static IReadOnlyList<ProgramDayDto> ToDays(this IReadOnlyList<ProgramDay> days) =>
        days.Select(day => new ProgramDayDto(day.Id, day.Title, day.Date, day.Subject, day.VideoIds, day.GameIds,
            day.GamePlaces?.Select(place => new ProgramGamePlaceDto(place.GameId, place.AfterVideo)).ToArray())).ToArray();
}
