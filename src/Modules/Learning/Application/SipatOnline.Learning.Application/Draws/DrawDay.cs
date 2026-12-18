namespace SipatOnline.Learning.Application.Draws;

/// <summary>A day of a training as a draw set ahead sees it: its position (from 1), its name and its date, when it has one.</summary>
public sealed record DrawDay(Guid Id, int Number, string Title, DateOnly? Date);
