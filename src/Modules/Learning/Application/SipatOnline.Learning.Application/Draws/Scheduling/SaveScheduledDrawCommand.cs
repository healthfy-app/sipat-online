using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Scheduling;

/// <summary>
/// A draw set ahead in a training, new (no <paramref name="Id"/>) or changed while it waits: its name, the day of the training
/// (none: it is kept and waits to be put on a day) and the hour ("HH:mm", Brasília), and the same rules and prizes as a draw
/// made by hand. A photo sent as <c>keep:N</c> keeps the photo the prize N had.
/// </summary>
public sealed record SaveScheduledDrawCommand(Guid SipatEventId, Guid? Id, string? Name, Guid? DayId, string? Time, DrawMode Mode, DrawRule Rule,
    DrawChances Chances, IReadOnlyList<Guid>? UnitIds, IReadOnlyList<string>? PrizeNames, IReadOnlyList<string?>? PrizePhotos);
