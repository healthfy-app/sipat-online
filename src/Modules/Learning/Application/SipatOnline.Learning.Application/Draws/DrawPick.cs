namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// One thing that happened in a round, in order: a winner, an absent winner, or a round skipped. A winner keeps the ticket
/// drawn among the <see cref="Tickets"/> of the round's urn, so anyone can draw it again by hand; <see cref="By"/> is who did it.
/// </summary>
public sealed record DrawPick(int Order, int Round, Guid? PersonId, DrawPickKind Kind, DateTimeOffset At, int? Ticket = null, int? Tickets = null, string? By = null);
