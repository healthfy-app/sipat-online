namespace SipatOnline.Learning.Domain.Programs;

/// <summary>
/// One day of a SIPAT program, as in the "Seletor de módulos" sheet: a title or slogan, an optional date,
/// a main subject, the videos picked for the day (in order) and the games, quizzes or forms.
/// <paramref name="Id"/> is stable across edits, so applying the program again finds the same day.
/// <paramref name="GamePlaces"/>: where each game opens in the day. Read from a training, as the participant gets it;
/// written by the board, where it puts each one (null, or a game left out: it stays as far from the first video as it was).
/// </summary>
public sealed record ProgramDay(
    Guid Id,
    string Title,
    DateOnly? Date,
    string? Subject,
    IReadOnlyList<Guid> VideoIds,
    IReadOnlyList<Guid> GameIds,
    IReadOnlyList<ProgramGamePlace>? GamePlaces = null);
