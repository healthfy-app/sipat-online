using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Records;

/// <summary>
/// One thing that happened in the draw, as the record lists it: when, which prize, what (a winner, an absent one, a skip),
/// who, the ticket drawn among the round's tickets (counted from 1) and who did it.
/// </summary>
public sealed record DrawRecordEvent(
    int Order,
    DateTimeOffset At,
    int Prize,
    string? PrizeName,
    string? UnitName,
    DrawPickKind Kind,
    string? PersonName,
    int? Ticket,
    int? Tickets,
    string By);
