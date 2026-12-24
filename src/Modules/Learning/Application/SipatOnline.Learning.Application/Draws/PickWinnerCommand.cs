namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// Draws the winner of a round. <see cref="Absent"/>: the winner on the screen of whoever asks, <see cref="PersonId"/>, is not
/// there, and someone else is drawn.
/// </summary>
public sealed record PickWinnerCommand(Guid DrawId, int Round, bool Absent = false, Guid? PersonId = null);
